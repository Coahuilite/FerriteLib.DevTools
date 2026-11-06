using System.Text.Json;
using FerriteLib.UiKit.Kernel;
using FerriteLib.UiKit.Tools.Transport;

namespace FerriteLib.UiKit.Tools;

public sealed partial class ToolsWorkspace
{
    private int? costHost;
    private UiCostSampleSnapshot? costSample;
    private UiToolRequestResult? costRequest;
    public string CostPasses { get; set; } = "32"; // Visible UI choice, not a library/provider default.
    public object CostSample => new { host = costHost, snapshot = costSample, request = costRequest };
    public string CostSummary => costSample == null ? "Window cost: read the selected author's retained facts."
        : "Window cost · Host " + costHost + " · " + costSample.Status + " · " + costSample.State
          + " · " + costSample.CompletedPasses + " / " + costSample.RequestedPasses + " · " + costSample.Source
          + (costRequest == null ? "" : " · request " + costRequest.Request + ": " + costRequest.Status);
    public string CostDetails => costSample == null ? "" : JsonSerializer.Serialize(CostSample, RpcJson.Options);

    public UiCostSampleSnapshot ReadCostSample()
    {
        RequireActive();
        costSample = InstrumentConnection().ReadCostSample(); // Pure owner-thread projection; never starts/drains a sample.
        costHost = SelectedHost;
        if (costRequest != null) costRequest = Result(costRequest.Request);
        Notify();
        return costSample;
    }

    public UiToolRequestResult QueueCostSample(string requestId, int passes)
    {
        RequireActive();
        if (SelectedHost.HasValue && selfHosts.Contains(SelectedHost.Value))
            throw new InvalidOperationException("Tools self-inspection cannot request cost sampling.");
        UiToolRequestResult result = RequireConnection().QueueCostSample(requestId, new UiCostSampleRequest(passes));
        costRequest = result;
        Remember(result); // Same original semantic/cost ledger, not a second request owner.
        Report(result.Status + " · " + result.Reason);
        return result;
    }
}
