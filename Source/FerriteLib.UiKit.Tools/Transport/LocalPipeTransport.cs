using System.Collections.Concurrent;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using FerriteLib.UiKit.Kernel;

namespace FerriteLib.UiKit.Tools.Transport;

/// <summary>Optional current-user, single-client attachment. Only Pump touches the original UI owner.</summary>
public sealed class LocalPipeTransport : IDisposable
{
    private readonly ToolsApplication owner;
    private readonly string descriptor;
    private NamedPipeServerStream pipe = null!;
    private Task accepting = null!;
    private JsonRpcStream? rpc;
    private PipeOutput? output;
    private StreamReader? reader;
    private string client = "";
    private bool disposed;
    public string PipeName { get; }

    public LocalPipeTransport(ToolsApplication owner, string stateDirectory)
    {
        this.owner = owner;
        Directory.CreateDirectory(stateDirectory);
        PipeName = "ferritelib-uikit-" + Environment.ProcessId + "-" + owner.SessionId;
        descriptor = Path.Combine(stateDirectory, "uikit-" + owner.SessionId + ".session.json");
        Listen();
        WriteDescriptor("listening");
    }
    private void Listen()
    {
        pipe = new NamedPipeServerStream(PipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly, 65536, 65536);
        accepting = pipe.WaitForConnectionAsync();
    }
    private void WriteDescriptor(string state) => File.WriteAllText(descriptor, JsonSerializer.Serialize(new
    {
        product = "FerriteLib UiKit Tools", process = Environment.ProcessId, session = owner.SessionId,
        profile = ToolsCompatibility.Profile, capability = ToolsCompatibility.Capability,
        ferriteLibModule = typeof(UiHost).Assembly.ManifestModule.ModuleVersionId.ToString(),
        pipe = PipeName, state, currentUserOnly = true
    }, RpcJson.Options));

    public void Pump()
    {
        if (disposed) return;
        if (rpc == null && accepting.IsCompleted)
        {
            accepting.GetAwaiter().GetResult();
            client = "pipe/" + Guid.NewGuid().ToString("N");
            reader = new StreamReader(pipe, new UTF8Encoding(false), false, 4096, leaveOpen: true);
            output = new PipeOutput(pipe);
            rpc = new JsonRpcStream(reader, output, (method, p) => owner.DispatchClient(client, method, p));
            rpc.Start();
        }
        rpc?.Pump(wait: false);
        if (rpc?.IsClosed == true || output?.Failed == true)
        {
            CloseClient();
            Listen(); // A new connection gets a new client incarnation and must rediscover/claim.
        }
    }
    private void CloseClient()
    {
        var errors = new List<Exception>();
        void Attempt(string step, Action action)
        { try { action(); } catch (Exception error) { errors.Add(new InvalidOperationException(step, error)); } }
        var oldRpc = rpc; rpc = null;
        var oldOutput = output; output = null;
        var oldReader = reader; reader = null;
        string oldClient = client;
        client = "";
        Attempt("close-pipe-rpc", () => oldRpc?.Dispose());
        Attempt("release-client " + oldClient, () => owner.ReleaseClient(oldClient));
        Attempt("close-pipe-output", () => oldOutput?.Dispose());
        Attempt("close-pipe-stream", pipe.Dispose);
        Attempt("close-pipe-reader", () => oldReader?.Dispose());
        if (errors.Count > 0) throw new AggregateException("Pipe client detached with incomplete cleanup.", errors);
    }
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        var errors = new List<Exception>();
        try { CloseClient(); } catch (Exception error) { errors.Add(error); }
        try { WriteDescriptor("closed"); } catch (Exception error) { errors.Add(error); }
        if (errors.Count > 0) throw new AggregateException("Pipe transport closed with incomplete cleanup.", errors);
    }

    // A stopped client must not block the UI thread on a full OS pipe buffer.
    private sealed class PipeOutput : TextWriter
    {
        private readonly BlockingCollection<string> queue = new(32);
        private readonly CancellationTokenSource stop = new();
        private readonly StreamWriter writer;
        private int failed;
        internal bool Failed => Volatile.Read(ref failed) != 0;
        public override Encoding Encoding => Encoding.UTF8;
        internal PipeOutput(Stream stream)
        {
            writer = new StreamWriter(stream, new UTF8Encoding(false), 4096, leaveOpen: true);
            _ = Task.Run(async () =>
            {
                try
                {
                    foreach (string line in queue.GetConsumingEnumerable(stop.Token))
                    {
                        await writer.WriteLineAsync(line.AsMemory(), stop.Token);
                        await writer.FlushAsync(stop.Token);
                    }
                }
                catch (Exception error) when (error is IOException or OperationCanceledException or ObjectDisposedException)
                { Interlocked.Exchange(ref failed, 1); }
            });
        }
        public override void WriteLine(string? value)
        {
            if (Failed || !queue.TryAdd(value ?? "")) Interlocked.Exchange(ref failed, 1);
        }
        public override void Flush() { }
        protected override void Dispose(bool disposing) { stop.Cancel(); Interlocked.Exchange(ref failed, 1); base.Dispose(disposing); }
    }
}
