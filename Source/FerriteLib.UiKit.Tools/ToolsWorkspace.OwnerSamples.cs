using FerriteLib.UiKit.Kernel;

namespace FerriteLib.UiKit.Tools;

public sealed partial class ToolsWorkspace
{
    private object? ownerStats;
    private int? ownerStatsHost;
    private string ownerStatsTarget = "not-read";
    private UiToolRequestResult? ownerStatsRequest;
    public string OwnerSampleCalls { get; set; } = "64"; // UI choice; the library requires an explicit bound.
    public string OwnerStatsSummary { get; private set; } = "Host计时未读取 · 调用/event统计，不是FPS";
#if FER_OWNER_SAMPLING
    private UiToolConnection? retiredStatsConnection;
#endif
    public Func<int, bool>? IsOwnedPreview { get; set; }
    public object OwnerStats => new { host = ownerStatsHost, targetKind = ownerStatsTarget, snapshot = ownerStats, request = ownerStatsRequest };

    public object ReadOwnerStats()
    {
        RequireActive();
#if FER_OWNER_SAMPLING
        UiToolConnection selected = connection ?? retiredStatsConnection ?? InstrumentConnection();
        RetainOwnerStats(selected);
        Notify();
        return OwnerStats;
#else
        throw new NotSupportedException("Use the explicit Current09 OwnerSampling build and its paired FL carrier.");
#endif
    }

    public UiToolRequestResult QueueOwnerStats(string requestId, int? calls)
    {
        RequireActive();
        if (SelectedHost.HasValue && selfHosts.Contains(SelectedHost.Value))
            throw new InvalidOperationException("Tools self-inspection cannot request owner sampling.");
#if FER_OWNER_SAMPLING
        UiToolConnection selected = RequireConnection();
        UiToolRequestResult result = calls.HasValue ? selected.QueueOwnerSample(requestId, calls.Value)
            : selected.QueueStopOwnerSample(requestId);
        ownerStatsRequest = result;
        Remember(result);
        Report(RequestFeedback(result));
        return result;
#else
        throw new NotSupportedException("Use the explicit Current09 OwnerSampling build and its paired FL carrier.");
#endif
    }

#if FER_OWNER_SAMPLING
    private void RetainOwnerStats(UiToolConnection selected)
    {
        UiOwnerStatsSnapshot snapshot = selected.ReadOwnerSample();
        ownerStats = snapshot;
        ownerStatsHost = SelectedHost;
        if (ownerStatsRequest != null) ownerStatsRequest = Result(ownerStatsRequest.Request);
        OwnerStatsSummary = "Host " + ownerStatsHost + " · " + (ownerStatsTarget == "tools-owned-preview" ? "Tools自有预览" : "外连Host") + " · " + snapshot.State
            + " · " + snapshot.CompletedCalls + "/" + snapshot.RequestedCalls + " 调用 · 缺 " + snapshot.MissingCalls
            + " · 丢弃 " + snapshot.DroppedCalls + (ownerStatsRequest == null ? "" : " · request " + ownerStatsRequest.Status);
    }
#endif
}
