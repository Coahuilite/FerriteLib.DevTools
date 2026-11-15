using System.Diagnostics;
using System.Text.Json;
using FerriteLib.UiKit.Kernel;
using FerriteLib.UiKit.Tools.Transport;

namespace FerriteLib.UiKit.Tools;

public sealed partial class ToolsWorkspace
{
    private readonly bool nativeSampling;
    private readonly BoundedResults<CompletedSample> sampleReports = new(4);
    private RunningSample? sample;
    private bool outline;
    private bool closedReported;
    public string SampleDetails { get; private set; } = "No completed sample. Capture and outline are independent; results are kept in memory until explicitly exported.";

    public ToolsWorkspace(bool nativeSampling = false) { this.nativeSampling = nativeSampling; }
    public bool Outline => outline;
    // Projection happens only on an explicit report read/export, never for each owner pass or at
    // completion. Cache the immutable JSON for repeat readers; the public/wire shape is unchanged.
    public JsonElement[] SampleReports => sampleReports.Snapshot().Select(report => report.Read()).ToArray();
    public object SamplingState => new { mode = nativeSampling ? "native-completed-pass" : "headless-structural-state",
        requested = sample?.Requested ?? 0, completed = sample?.Passes.Count ?? 0, active = sample != null,
        outline, reports = sampleReports.Count, evicted = sampleReports.Evicted };
    public string SamplingSummary => sample == null ? "Sampling off · " + sampleReports.Count + " retained reports · " + sampleReports.Evicted + " evicted"
        : "Sampling " + sample.Passes.Count + " / " + sample.Requested + " · " + sample.Mode;

    private UiToolConnection InstrumentConnection()
    {
        RequireActive();
        if (!SelectedHost.HasValue) throw new InvalidOperationException("Select a target first.");
        if (selfHosts.Contains(SelectedHost.Value)) throw new InvalidOperationException("Tools self-inspection cannot sample or outline itself.");
        connection ??= UiHost.ConnectLiveTools(SelectedHost.Value, ToolsCompatibility.Minimum, ToolsCompatibility.Maximum, UiToolAccess.ReadOnly);
        if (connection.IsClosed) throw new InvalidOperationException("The selected target is closed; selection is retained.");
        return connection;
    }

    public UiToolDiagnostics ReadDiagnostics() => RequireConnection().ReadDiagnostics();

    public void SetOutline(bool enabled)
    {
        if (!nativeSampling) throw new NotSupportedException("Outline needs a real native Draw callback; headless has no painted geometry.");
        UiToolConnection selected = InstrumentConnection();
        selected.SetInstruments(geometry: sample != null, overlay: enabled, timing: sample != null);
        outline = enabled;
        Report(enabled ? "Outline on. Capture remains independent." : "Outline off.");
    }

    public void BeginSample(int passes = 32)
    {
        if (passes < 1 || passes > 32) throw new ArgumentOutOfRangeException(nameof(passes), "Choose 1..32 completed passes.");
        if (sample != null) throw new InvalidOperationException("Stop the current sample before starting another.");
        UiToolConnection selected = InstrumentConnection();
        long baseline = nativeSampling ? selected.ReadDiagnostics().Geometry?.Pass ?? -1 : ReadCurrentState().Frame;
        sample = new RunningSample(SelectedHost!.Value, passes, nativeSampling ? "native-completed-pass" : "headless-structural-state", baseline);
        if (nativeSampling) selected.SetInstruments(geometry: true, overlay: outline, timing: true);
        Report("Sampling armed for " + passes + ". Only the selected original owner's completed passes count.");
    }

    // Native owners call this from their normal callback. Reads never call it or create a pass.
    public void Tick()
    {
        if (connection?.IsClosed == true)
        {
            FinishSample("target-closed");
            outline = false;
            if (!closedReported) { closedReported = true; Report("Closed — selected identity is retained. Choose another target explicitly."); }
            return;
        }
        if (sample == null) return;
        if (Stopwatch.GetTimestamp() >= sample.Deadline) { FinishSample("owner-deadline; partial-result-retained"); return; }
        if (!nativeSampling) return;
        UiToolDiagnostics diagnostics = RequireConnection().ReadDiagnostics();
        if (diagnostics.Geometry is UiDevGeometrySnapshot geometry && geometry.Pass != sample.LastPass)
        {
            sample.LastPass = geometry.Pass;
            sample.Passes.Add(new { geometryPass = geometry.Pass, diagnostics });
            SampleProgress();
        }
    }

    public void OwnerAdvanced(int identity)
    {
        Tick();
        if (nativeSampling || sample == null || sample.Host != identity) return;
        UiHostObservation observation = ReadCurrentState();
        if (observation.Status == UiObservationStatus.NotFound) { FinishSample("target-closed"); return; }
        if (observation.Frame == sample.LastPass) return;
        sample.LastPass = observation.Frame;
        sample.Passes.Add(new { structuralObservation = observation, nativeGeometry = "Unsupported" });
        SampleProgress();
    }

    private UiHostObservation ReadCurrentState() => UiHost.ObserveLiveHost(SelectedHost!.Value, new UiObservationBudget(128, 16, 1024, 64));
    private void SampleProgress()
    {
        if (sample!.Passes.Count == sample.Requested) FinishSample("requested-passes-completed");
        else Notify();
    }
    public void StopSample() => FinishSample("explicit-stop; partial-result-retained");
    private void FinishSample(string reason)
    {
        if (sample == null) return;
        RunningSample done = sample;
        sample = null;
        string status = done.Passes.Count == done.Requested ? "Completed" : done.Passes.Count > 0 ? "Partial" : "NotSampled";
        sampleReports.Add(new CompletedSample(new { done.Host, done.Mode, done.StartedAtUtc,
            done.Requested, completed = done.Passes.Count, status, reason, passes = Array.AsReadOnly(done.Passes.ToArray()) }));
        SampleDetails = status + " · Host " + done.Host + " · " + done.Mode + "\n"
            + done.Passes.Count + " / " + done.Requested + " completed · last source pass " + done.LastPass + "\n" + reason;
        if (nativeSampling && connection is { IsClosed: false }) connection.SetInstruments(geometry: false, overlay: outline, timing: false);
        Report(status + " · " + done.Passes.Count + " / " + done.Requested + " · " + reason);
    }

    private sealed class RunningSample
    {
        internal RunningSample(int host, int requested, string mode, long baseline)
        { Host = host; Requested = requested; Mode = mode; LastPass = baseline; }
        internal int Host { get; }
        internal int Requested { get; }
        internal string Mode { get; }
        internal DateTime StartedAtUtc { get; } = DateTime.UtcNow;
        internal long Deadline { get; } = Stopwatch.GetTimestamp() + 10 * Stopwatch.Frequency;
        internal long LastPass { get; set; }
        // These are original detached diagnostics/observations, not Host, node or model references.
        // They stay private until serialized; no mutable list/tree escapes to a caller.
        internal List<object> Passes { get; } = new(32);
    }

    private sealed class CompletedSample
    {
        private object? snapshot;
        private JsonElement? json;
        internal CompletedSample(object snapshot) { this.snapshot = snapshot; }
        internal JsonElement Read()
        {
            if (!json.HasValue)
            {
                json = JsonSerializer.SerializeToElement(snapshot, RpcJson.Options);
                snapshot = null; // Do not retain both the detached graph and its JSON after projection.
            }
            return json.Value;
        }
    }
}
