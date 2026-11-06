using FerriteLib.UiKit.Kernel;
using System.Text.Json;
using FerriteLib.UiKit.Tools.Transport;

namespace FerriteLib.UiKit.Tools;

public sealed partial class ToolsWorkspace
{
    private UiToolConnection? connection;
    private readonly BoundedResults<JsonElement> captures = new(16);
    private readonly Dictionary<string, UiToolRequestResult> requests = new(StringComparer.Ordinal);

    public JsonElement[] Captures => captures.Snapshot();
    public UiToolRequestResult[] Requests
    {
        get
        {
            if (connection != null)
                foreach (string id in requests.Keys.ToArray())
                    if (connection.Result(id) is UiToolRequestResult result) requests[id] = result;
            return requests.Values.ToArray();
        }
    }
    public UiToolAccess? Access => connection?.Access;

    public void Connect(int identity, UiToolAccess access)
    {
        RequireActive();
        if (selfHosts.Contains(identity) && access == UiToolAccess.Operate)
            throw new InvalidOperationException("Tools self-inspection is read only; it cannot operate or sample itself.");
        SelectHost(identity);
        requests.Clear();
        connection = UiHost.ConnectLiveTools(identity, ToolsCompatibility.Minimum, ToolsCompatibility.Maximum, access);
        Notice = "Connected " + identity + " · " + access + ". Capture is read only; operations wait for the original owner.";
        Notify();
    }

    public UiToolSnapshot Capture(UiObservationBudget? budget = null, string? subtree = null)
    {
        RequireActive();
        UiToolSnapshot snapshot = RequireConnection().Capture(budget, subtree);
        // Retain only public data, not the typed choice/owner references behind live action addresses.
        captures.Add(JsonSerializer.SerializeToElement(snapshot, RpcJson.Options));
        ShowReading(snapshot.Observation);
        return snapshot;
    }

    public UiToolRequestResult Queue(string requestId, string targetId, UiToolValue value)
    {
        RequireActive();
        UiToolRequestResult result = RequireConnection().Queue(requestId, targetId, value);
        Remember(result);
        Notice = result.Status + " · " + result.Reason;
        Notify();
        return result;
    }

    public UiToolRequestResult? Result(string requestId)
    {
        UiToolRequestResult? result = connection?.Result(requestId) ?? (requests.TryGetValue(requestId, out var prior) ? prior : null);
        if (result != null) Remember(result);
        return result;
    }

    public void Disconnect()
    {
        StopTargetWork();
        Notice = "Disconnected. The selected identity is retained; pending operations are closed.";
        Notify();
    }

    private void Remember(UiToolRequestResult result)
    {
        if (requests.ContainsKey(result.Request) || requests.Count < 256) requests[result.Request] = result;
    }
    private UiToolConnection RequireConnection() => connection ?? throw new InvalidOperationException("Connect to the selected Host first.");

    partial void StopTargetWork()
    {
        FinishSample("disconnect-or-target-change; partial-result-retained");
        outline = false;
        closedReported = false;
        if (connection == null) return;
        connection.Dispose();
        foreach (string id in requests.Keys.ToArray())
        {
            UiToolRequestResult? result = connection.Result(id);
            if (result != null) requests[id] = result;
        }
        connection = null;
    }
}
