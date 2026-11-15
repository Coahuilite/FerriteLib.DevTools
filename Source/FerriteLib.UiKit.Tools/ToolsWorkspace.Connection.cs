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
    internal string ConnectionState => connection == null ? "Disconnected" : connection.IsClosed ? "Closed" : "Connected";
    public object? RetainedDiagnostics => connection is { IsClosed: false } ? connection.ReadDiagnostics() : null;

    /// <summary>One actual target draw; never changes the selected node or acquires a replacement connection.</summary>
    public IDisposable? SuppressTargetAnnotations(int identity)
    {
#if FER_WINDOW_SHELL
        if (SelectedHost != identity || connection is not { IsClosed: false } selected) return null;
        IDisposable ink = selected.SuppressSelectionOutline();
        try
        {
            if (outline) selected.SetInstruments(geometry: sample != null, overlay: false, timing: sample != null);
            return new TargetAnnotationScope(selected, ink, outline, sample != null);
        }
        catch { ink.Dispose(); throw; }
#else
        if (outline || ReadHighlight() != null)
            throw new NotSupportedException("Clean export with selection requires the separate WindowShell/selection-presentation build and its paired carrier.");
        return null;
#endif
    }

#if FER_WINDOW_SHELL
    private sealed class TargetAnnotationScope : IDisposable
    {
        private readonly UiToolConnection selected;
        private IDisposable? ink;
        private readonly bool restoreOverlay, sampling;
        internal TargetAnnotationScope(UiToolConnection selected, IDisposable ink, bool restoreOverlay, bool sampling)
        { this.selected = selected; this.ink = ink; this.restoreOverlay = restoreOverlay; this.sampling = sampling; }
        public void Dispose()
        {
            IDisposable? owned = Interlocked.Exchange(ref ink, null);
            if (owned == null) return;
            try { if (restoreOverlay && !selected.IsClosed) selected.SetInstruments(geometry: sampling, overlay: true, timing: sampling); }
            finally { owned.Dispose(); }
        }
    }
#endif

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
        budget ??= new UiObservationBudget(); // Preserve the direct caller's original FL default; RPC supplies its own budget.
        UiToolSnapshot snapshot = RequireConnection().Capture(budget, subtree);
        // Retain only public data, not the typed choice/owner references behind live action addresses.
        captures.Add(JsonSerializer.SerializeToElement(snapshot, RpcJson.Options));
        ShowReading(snapshot.Observation, subtree, budget);
        return snapshot;
    }

    public UiToolRequestResult Queue(string requestId, string targetId, UiToolValue value)
    {
        RequireActive();
        UiToolRequestResult result = RequireConnection().Queue(requestId, targetId, value);
        Remember(result);
        Notice = RequestFeedback(result);
        Notify();
        return result;
    }

    public UiToolRequestResult? Result(string requestId)
    {
        UiToolRequestResult? result = connection?.Result(requestId) ?? (requests.TryGetValue(requestId, out var prior) ? prior : null);
        // Keep result retrieval independent of UI observer callbacks; the next UI refresh projects this notice.
        if (result != null) { Remember(result); Notice = RequestFeedback(result); }
        return result;
    }

    public void Disconnect()
    {
        StopTargetWork();
        Notice = "Disconnected · Host " + SelectedHost + " retained. 未尝试的 pending 已关闭；已发生业务不撤回。保留同 requestId 结果，未知结果不得重放。";
        Notify();
    }

    private void Remember(UiToolRequestResult result)
    {
        if (requests.ContainsKey(result.Request) || requests.Count < 256) requests[result.Request] = result;
    }
    private static string RequestFeedback(UiToolRequestResult result) => result.Status + " · " + result.Reason
        + " · requestId " + result.Request + " · attempted=" + result.Attempted
        + (result.Status.ToString() == "Queued" ? "\n这是排队时的结果；现在是否已执行须查同 requestId，不换 ID 重放。"
            : result.Status.ToString() == "Handled" ? "\n原 owner 已处理；另读模型／草稿及业务、磁盘、运行发布回执。" : "\n核原原因与实际业务状态，不自动重试。");
    private UiToolConnection RequireConnection() => connection ?? throw new RpcFault(-32006,
        "Disconnected · selected Host " + (SelectedHost?.ToString() ?? "(none)")
        + ". No target connection; selection and retained request results are unchanged. Explicit targets/connect is required for a new connection; do not replay unknown operations.");

    partial void StopTargetWork()
    {
        var errors = new List<Exception>();
        try { FinishSample("disconnect-or-target-change; partial-result-retained"); }
        catch (Exception error) { errors.Add(new InvalidOperationException("finish-sample", error)); }
        outline = false;
        closedReported = false;
        UiToolConnection? owned = connection;
        connection = null; // Logical detach; never retry a possibly non-idempotent Dispose.
        if (owned != null)
        {
            try { owned.Dispose(); }
            catch (Exception error) { errors.Add(new InvalidOperationException("dispose-target-connection", error)); }
#if FER_OWNER_SAMPLING
            retiredStatsConnection = owned; // Detached numeric data only; materialize on explicit timing/read.
#endif
            foreach (string id in requests.Keys.ToArray())
            {
                try { if (owned.Result(id) is UiToolRequestResult result) requests[id] = result; }
                catch (Exception error) { errors.Add(new InvalidOperationException("retain-request-result " + id, error)); }
            }
        }
        if (errors.Count > 0) throw new AggregateException("Target cleanup incomplete; selected Host " + SelectedHost + " retained.", errors);
    }
}
