using System.Text.Json;
using FerriteLib.UiKit.Kernel;
using FerriteLib.UiKit.Tools.Transport;

namespace FerriteLib.UiKit.Tools;

public sealed partial class ToolsApplication
{
    public string SessionId { get; } = Guid.NewGuid().ToString("N");
    private string currentClient = "stdio";
    private string? externalWriter;
    public string? ExternalWriter => externalWriter;

    public object? DispatchClient(string client, string method, JsonElement parameters)
    {
        string previous = currentClient;
        currentClient = client;
        try
        {
            if (externalWriter != null && externalWriter != client && !IndependentRead(method))
                throw new RpcFault(-32020, "Another external client owns writes and shared target selection; human controls remain available.");
            if (method == "session/claim")
            {
                VerifySession(parameters);
                if (!writable) throw new RpcFault(-32001, "This preview was not started with --writable.");
                if (externalWriter != null && externalWriter != client) throw new RpcFault(-32020, "An external writer is already attached.");
                externalWriter = client;
                return new { SessionId, writer = client, state = "claimed" };
            }
            if (method == "session/release")
            {
                VerifySession(parameters);
                bool held = externalWriter == client;
                ReleaseClient(client);
                return new { SessionId, state = held ? "released; preview-window-retained" : "no-lease-for-this-client" };
            }
            return Dispatch(method, parameters);
        }
        finally { currentClient = previous; }
    }

    private static bool IndependentRead(string method) => method is "tools/info" or "hosts/list" or "hosts/read"
        or "workspace/state" or "documents/list" or "documents/status" or "documents/location" or "samples/state"
        or "requests/result" or "frame/state" or "viewport/read" or "stage/read" or "stage/export-state"
        or "session/claim" or "session/release" or "previews/list" or "instruments/read" or "documents/measure/read"
        or "targets/hit-test" or "stage/hit-test" or "stage/editor";

    private void VerifySession(JsonElement p)
    {
        if (String(p, "session") != SessionId || String(p, "profile") != ToolsCompatibility.Profile
            || String(p, "ferriteLibModule") != typeof(UiHost).Assembly.ManifestModule.ModuleVersionId.ToString())
            throw new RpcFault(-32021, "Preview identity changed; rediscover this process/session/profile/carrier before reconnecting.");
    }
    private void RequireExternalWrite()
    {
        // Keep the original stdio contract: its first explicit write acquires the sole external lease.
        if (externalWriter == null && currentClient == "stdio") externalWriter = currentClient;
        if (externalWriter != currentClient)
            throw new RpcFault(-32020, "Claim this discovered session before writing; another external writer cannot be displaced.");
    }
    public void ReleaseClient(string client)
    {
        if (externalWriter != client) return;
        externalWriter = null;
        workspace.Disconnect(); // Retire queued capabilities, never dispose the user's Host/window.
    }
}
