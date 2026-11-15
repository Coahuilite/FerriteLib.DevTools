using System.Diagnostics;
using FerriteLib.UiKit.Kernel;

namespace FerriteLib.UiKit.Tools;

/// <summary>Detached, bounded measurements of original synchronous document calls; never a parser or scheduler.</summary>
internal sealed class DocumentCallMeasurement
{
    private readonly BoundedResults<Call> changes = new(32);
    private readonly Dictionary<(long Epoch, bool Reload, bool Watching, string Outcome), Group> groups = new();
    private Call? pendingPaint, firstCommitted;
    private long sequence;
    private long epoch, lastStatus = -1, groupsEvicted;
    private int lastDefinition = -1;
    private IReadOnlyList<object> epochSources = Array.Empty<object>();
    private string state = "Measuring";
    internal bool Enabled { get; private set; } = true;
    internal DocumentCallMeasurement(int host) { Host = host; }
    internal int Host { get; }
    private sealed class Group
    {
        public string Kind { get; init; } = "";
        public long Epoch { get; init; }
        public long FirstCallSequence { get; init; }
        public long LastCallSequence { get; set; }
        public int Definition { get; init; }
        public long StatusRevision { get; init; }
        public IReadOnlyList<object> Sources { get; init; } = Array.Empty<object>();
        public long Count { get; set; }
        public long TotalElapsedTicks { get; set; }
        public long MinimumElapsedTicks { get; set; } = long.MaxValue;
        public long MaximumElapsedTicks { get; set; }
    }
    private sealed class Call
    {
        public long Sequence { get; init; }
        public long Epoch { get; init; }
        public string Operation { get; init; } = "";
        public string Outcome { get; init; } = "";
        public bool Watching { get; init; }
        public bool PendingBefore { get; init; }
        public bool PendingAfter { get; init; }
        public long ElapsedTicks { get; init; }
        public int Host { get; init; }
        public int FrameBefore { get; init; }
        public int DefinitionBefore { get; init; }
        public int DefinitionAfter { get; init; }
        public long StatusBefore { get; init; }
        public long StatusAfter { get; init; }
        public UiReloadReport? LastReport { get; init; }
        public IReadOnlyList<UiReloadReport>? ManualReports { get; init; }
        public IReadOnlyList<object> SourcesAfter { get; init; } = Array.Empty<object>();
        public int? FirstRepaintFrame { get; set; }
    }

    internal IReadOnlyList<UiReloadReport>? Invoke(UiDocumentService documents, UiHost host, bool reload)
    {
        long statusBefore = documents.StatusRevision;
        int frame = host.Session.Frame, definition = host.DefinitionRevision;
        bool watching = documents.AutoWatch, pending = documents.HasPending;
        UiReloadReport? priorReport = documents.LastReport;
        string operation = reload ? "ReloadAll" : "Pump";
        IReadOnlyList<UiReloadReport>? reports = null;
        bool committed = false, returned = false;
        long started = Stopwatch.GetTimestamp();
        try
        {
            if (reload) reports = documents.ReloadAll();
            else committed = documents.Pump();
            returned = true;
            return reports;
        }
        finally
        {
            // Stop before inspecting reports, copying source facts or updating Tools aggregates.
            long elapsed = Stopwatch.GetTimestamp() - started;
            if (reload && reports != null) committed = reports.Any(r => r.Accepted);
            long statusAfter = documents.StatusRevision;
            UiReloadReport? last = documents.LastReport;
            bool pendingAfter = documents.HasPending;
            bool newReport = !ReferenceEquals(priorReport, last);
            string outcome = !returned ? "Exception" : committed ? "Committed"
                : reload && reports?.Any(r => r.Rejected) == true ? "Rejected"
                : reload && reports?.Any(r => r.Skipped) == true ? "Skipped"
                : reload && reports?.Any(r => r.Duplicate) == true ? "Duplicate"
                : newReport && last?.Rejected == true ? "Rejected"
                : newReport && last?.Skipped == true ? "Skipped"
                : statusAfter != statusBefore ? "StatusChanged"
                : pending || pendingAfter ? "Pending" : "Quiet";
            int definitionAfter = host.DefinitionRevision;
            if (statusAfter != lastStatus || definitionAfter != lastDefinition)
            {
                epoch++; lastStatus = statusAfter; lastDefinition = definitionAfter;
                epochSources = Array.AsReadOnly(documents.Snapshots.Select(s => (object)new { s.Source.Id, s.Source.Path,
                    s.Version, s.FailedVersion, s.HasLastGood, s.UsesEmbeddedFallback }).ToArray());
            }
            sequence++;
            var key = (epoch, reload, watching, outcome);
            if (!groups.TryGetValue(key, out Group? group))
            {
                if (groups.Count == 32)
                { groups.Remove(groups.MinBy(p => p.Value.FirstCallSequence).Key); groupsEvicted++; }
                groups.Add(key, group = new Group { Kind = operation + "/" + (watching ? "WatchOn" : "WatchOff") + "/" + outcome,
                    Epoch = epoch, FirstCallSequence = sequence,
                    Definition = definitionAfter, StatusRevision = statusAfter, Sources = epochSources });
            }
            group.LastCallSequence = sequence;
            group.Count++; group.TotalElapsedTicks += elapsed;
            group.MinimumElapsedTicks = Math.Min(group.MinimumElapsedTicks, elapsed);
            group.MaximumElapsedTicks = Math.Max(group.MaximumElapsedTicks, elapsed);
            if (outcome is not ("Quiet" or "Pending") || reload)
            {
                var call = new Call { Sequence = sequence, Epoch = epoch, Operation = operation, Outcome = outcome,
                    Watching = watching, PendingBefore = pending, PendingAfter = pendingAfter, ElapsedTicks = elapsed, Host = Host,
                    FrameBefore = frame, DefinitionBefore = definition, DefinitionAfter = host.DefinitionRevision,
                    StatusBefore = statusBefore, StatusAfter = statusAfter, LastReport = newReport ? last : null,
                    ManualReports = reports == null ? null : Array.AsReadOnly(reports.ToArray()), SourcesAfter = epochSources };
                changes.Add(call);
                if (committed) { firstCommitted ??= call; pendingPaint = call; }
            }
        }
    }

    internal void NotePaint(UiHost host, UiFrame frame)
    {
        if (!Enabled || frame.Phase != UiFramePhase.Repaint || pendingPaint == null || !host.Session.IsActive) return;
        if (host.DefinitionRevision == pendingPaint.DefinitionAfter)
            pendingPaint.FirstRepaintFrame = host.Session.Frame;
        pendingPaint = null; // A superseded definition is not attributed to a later paint.
    }
    internal void Stop(string reason) { Enabled = false; state = reason; pendingPaint = null; }

    private static double Milliseconds(long ticks) => ticks * (1000d / Stopwatch.Frequency);
    // Only immutable values and owned read-only lists leave the collector. A later Pump/paint cannot
    // alter a previously returned read, including the first-commit paint association.
    private static object? Snapshot(Call? call) => call == null ? null : new
    {
        call.Sequence, call.Epoch, call.Operation, call.Outcome, call.Watching, call.PendingBefore, call.PendingAfter,
        ElapsedMs = Milliseconds(call.ElapsedTicks), call.Host, call.FrameBefore, call.DefinitionBefore, call.DefinitionAfter,
        call.StatusBefore, call.StatusAfter, call.LastReport, call.ManualReports, call.SourcesAfter, call.FirstRepaintFrame
    };
    internal object Read() => new { host = Host, enabled = Enabled, state, calls = sequence,
        measurement = "synchronous original UiDocumentService call elapsed; includes its file I/O, locks and scheduling waits; excludes Tools aggregation and RPC",
        pumpPlacement = "opt-in explicit Pump before native preview draw; the original Host still performs its ordinary BeginFrame Pump (not timed here)",
        cpuMs = (double?)null, gpuMs = (double?)null,
        timerFrequency = Stopwatch.Frequency, timerTickMs = 1000d / Stopwatch.Frequency,
        firstMeaning = "first committed call after this measurement was armed; not preview construction or historical first adoption",
        firstCommitted = Snapshot(firstCommitted), groups = Array.AsReadOnly(groups.Values.Select(g => new
        {
            g.Kind, g.Epoch, g.FirstCallSequence, g.LastCallSequence, g.Definition, g.StatusRevision, g.Sources, g.Count,
            TotalElapsedMs = Milliseconds(g.TotalElapsedTicks), MinimumElapsedMs = Milliseconds(g.MinimumElapsedTicks),
            MaximumElapsedMs = Milliseconds(g.MaximumElapsedTicks), MeanElapsedMs = Milliseconds(g.TotalElapsedTicks) / g.Count
        }).ToArray()), groupCapacity = 32, groupsEvicted,
        changedOrManualCalls = Array.AsReadOnly(changes.Snapshot().Select(Snapshot).ToArray()), capacity = changes.Capacity, changes.Evicted,
        sources = "groups are split by actual status/definition epoch and watch setting; compare source versions and state before treating intervals as one steady input",
        outcomes = "Committed means at least one original batch committed; inspect source versions and reports for mixed-document calls. Pending/debounce/deferred calls are not Quiet; unchanged manual reports remain Skipped" };
}
