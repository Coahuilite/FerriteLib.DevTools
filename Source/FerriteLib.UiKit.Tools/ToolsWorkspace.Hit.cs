using FerriteLib.UiKit.Kernel;
using FerriteLib.UiKit.Tools.Transport;

namespace FerriteLib.UiKit.Tools;

public sealed partial class ToolsWorkspace
{
    private void RequireHitTarget(int identity)
    {
        RequireActive();
#if FER_COORDINATE_HIT
        if (SelectedHost != identity)
            throw new RpcFault(-32021, "Selected Host differs from the requested hit target; no target was substituted.");
#else
        throw new NotSupportedException("Use the explicit coordinate-hit Tools build and matching FL carrier.");
#endif
    }
    public UiHostObservation HitTest(int identity, UiLayoutPoint windowPoint)
    {
        RequireHitTarget(identity);
#if FER_COORDINATE_HIT
        return RequireConnection().HitTest(windowPoint);
#else
        throw new NotSupportedException("Coordinate inspection was not compiled in this Tools build.");
#endif
    }
    // Only an explicit selection action may open a connection. HitTest itself never does.
    public void PrepareCoordinateSelection(int identity)
    {
        RequireHitTarget(identity);
        InstrumentConnection();
    }
    public void SelectHit(UiHostObservation hit)
    {
        RequireHitTarget(hit.Host);
        if (hit.Status != UiObservationStatus.Sampled || hit.Nodes.Count != 1)
            throw new InvalidOperationException("Only a current original topmost node can be selected.");
        string key = hit.Nodes[0].Key;
        Read(key); // Original bounded observation; no Capture, action or advancement.
        SelectNode(key);
    }
}
