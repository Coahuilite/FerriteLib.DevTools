using System;
using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace FerriteLib.UiKit.Tools.Transport;

/// <summary>Bounded local JSON-RPC framing. Only Pump invokes the UI owner.</summary>
public sealed class JsonRpcStream : IDisposable
{
    public const int MaximumMessageCharacters = 262144;
    private readonly BlockingCollection<string> incoming = new(32);
    private readonly CancellationTokenSource stop = new();
    private readonly TextReader reader;
    private readonly TextWriter writer;
    private readonly Func<string, JsonElement, object?> dispatch;
    private readonly Action? disconnected;
    private Task? reading;
    private bool closed;

    public JsonRpcStream(TextReader reader, TextWriter writer,
        Func<string, JsonElement, object?> dispatch, Action? disconnected = null)
    {
        this.reader = reader;
        this.writer = writer;
        this.dispatch = dispatch;
        this.disconnected = disconnected;
    }

    public void Start()
    {
        if (reading != null) throw new InvalidOperationException("The protocol reader is already running.");
        reading = Task.Run(ReadMessages);
    }

    private void ReadMessages()
    {
        try
        {
            while (!stop.IsCancellationRequested)
            {
                string? line = ReadBoundedLine();
                if (line == null) break;
                incoming.Add(line, stop.Token);
            }
        }
        catch (OperationCanceledException) { }
        catch (IOException) { }
        catch (ObjectDisposedException) { }
        finally { incoming.CompleteAdding(); }
    }

    private string? ReadBoundedLine()
    {
        var buffer = new StringBuilder();
        bool oversized = false;
        while (true)
        {
            int ch = reader.Read();
            if (ch == -1 || ch == '\n')
            {
                if (oversized) return "{\"oversized\":true}";
                return ch == -1 && buffer.Length == 0 ? null : buffer.ToString();
            }
            if (ch == '\r') continue;
            if (buffer.Length < MaximumMessageCharacters) buffer.Append((char)ch);
            else oversized = true;
        }
    }

    /// <summary>Call on the original UI owner. A graphical host uses wait=false.</summary>
    public bool Pump(bool wait)
    {
        if (closed) return false;
        string? line;
        bool available = wait
            ? incoming.TryTake(out line, Timeout.Infinite, stop.Token)
            : incoming.TryTake(out line);
        if (available)
        {
            Respond(line!);
            return true;
        }
        if (incoming.IsCompleted)
        {
            closed = true;
            disconnected?.Invoke();
        }
        return false;
    }

    public bool IsClosed => closed;

    private void Respond(string line)
    {
        JsonElement? id = null;
        bool notification = false;
        try
        {
            using JsonDocument message = JsonDocument.Parse(line, new JsonDocumentOptions { MaxDepth = 32 });
            JsonElement root = message.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("jsonrpc", out var version)
                || version.ValueKind != JsonValueKind.String || version.GetString() != "2.0" || !root.TryGetProperty("method", out var method)
                || method.ValueKind != JsonValueKind.String)
                throw new RpcFault(-32600, "Expected one JSON-RPC 2.0 request object.");
            if (root.TryGetProperty("id", out var requestId))
            {
                if (requestId.ValueKind != JsonValueKind.String && requestId.ValueKind != JsonValueKind.Number)
                    throw new RpcFault(-32600, "Request id must be a string or number.");
                id = requestId.Clone();
            }
            else notification = true;
            JsonElement parameters = root.TryGetProperty("params", out var p) ? p : default;
            object? result = dispatch(method.GetString()!, parameters);
            if (!notification) Write(new { jsonrpc = "2.0", id, result });
        }
        catch (JsonException ex) { WriteError(id, -32700, ex.Message); }
        catch (RpcFault ex) { if (!notification) WriteError(id, ex.Code, ex.Message); }
        catch (NotSupportedException ex) { if (!notification) WriteError(id, -32004, "Unsupported: " + ex.Message); }
        catch (ObjectDisposedException ex) { if (!notification) WriteError(id, -32005, "Closed: " + ex.Message); }
        catch (ArgumentException ex) { if (!notification) WriteError(id, -32602, ex.Message); }
        catch (Exception ex) { if (!notification) WriteError(id, -32603, ex.GetType().Name + ": " + ex.Message); }
    }

    private void WriteError(JsonElement? id, int code, string message) =>
        Write(new { jsonrpc = "2.0", id, error = new { code, message } });

    private void Write(object envelope)
    {
        writer.WriteLine(JsonSerializer.Serialize(envelope, RpcJson.Options));
        writer.Flush();
    }

    public void Dispose()
    {
        if (stop.IsCancellationRequested) return;
        stop.Cancel();
        // The stream owner closes its own pipe/stdio. A pending read never invokes UI.
        closed = true;
        disconnected?.Invoke();
    }
}

public sealed class RpcFault : Exception
{
    public RpcFault(int code, string message) : base(message) { Code = code; }
    public int Code { get; }
}

public static class RpcJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };
}
