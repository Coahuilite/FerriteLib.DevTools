using System.Text.Json;
using FerriteLib.UiKit.Kernel;
using FerriteLib.UiKit.Tools.Transport;

namespace FerriteLib.UiKit.Tools;

public sealed partial class ToolsApplication
{
    private readonly Dictionary<int, DocumentCallMeasurement> documentMeasurements = new();
    private readonly BoundedResults<JsonElement> closedDocumentMeasurements = new(4);
    private object ReadHostAvailability()
    {
        int? identity = workspace.SelectedHost;
        UiDocumentService? docs = identity.HasValue && previews.TryGetValue(identity.Value, out var preview)
            ? preview.Page switch { IToolsDocumentPage p => p.Documents, UiPreviewInstance p => p.Documents, _ => null } : null;
        bool active = identity.HasValue && previews.TryGetValue(identity.Value, out var owned) && owned.Host.Session.IsActive;
        return new { host = identity, connection = workspace.ConnectionState, access = workspace.Access,
            ownedPreview = identity.HasValue && previews.ContainsKey(identity.Value),
            documentOwner = docs != null, documentCallMeasurement = new { built = true, nativeOwner = native,
                available = native && active && docs?.Snapshots.Count > 0 },
            coordinateHitTest = new { built = ToolsCompatibility.CoordinateHitTest == 1,
                nativeOwner = native,
                connectedTarget = workspace.ConnectionState == "Connected",
                space = "logical Host-window; desktop input uses stage framebuffer pixels and matching target/view revisions",
                qualification = "original completed draw; result status/reason decides current point availability" },
            preview = identity.HasValue && previews.ContainsKey(identity.Value) ? ReadPreviewCapability(identity)
                : new { kind = "NotOwned", reason = "No Tools-owned preview; external Host availability comes from original hosts/read or connection status." } };
    }
    private object StartDocumentMeasurement(int identity)
    {
        if (!native) throw new NotSupportedException("Document call measurement requires the real native owner callback.");
        if (DocumentsFor(identity).Snapshots.Count == 0) throw new NotSupportedException("This preview has no registered author documents.");
        if (documentMeasurements.TryGetValue(identity, out var running) && running.Enabled)
            throw new InvalidOperationException("Stop the existing document measurement before starting a new one.");
        documentMeasurements[identity] = new DocumentCallMeasurement(identity);
        return ReadDocumentMeasurement(identity);
    }
    private object StopDocumentMeasurement(int identity)
    {
        if (documentMeasurements.TryGetValue(identity, out var measurement)) measurement.Stop("Stopped");
        return ReadDocumentMeasurement(identity);
    }
    private object ReadDocumentMeasurement(int identity)
    {
        if (documentMeasurements.TryGetValue(identity, out var measurement)) return measurement.Read();
        foreach (JsonElement closed in closedDocumentMeasurements.Snapshot().Reverse())
            if (closed.GetProperty("host").GetInt32() == identity) return closed;
        DocumentsFor(identity);
        return new { host = identity, state = "NotSampled", enabled = false };
    }
    private void RetireDocumentMeasurement(int identity)
    {
        if (!documentMeasurements.Remove(identity, out var measurement)) return;
        measurement.Stop("Closed");
        closedDocumentMeasurements.Add(JsonSerializer.SerializeToElement(measurement.Read(), RpcJson.Options));
    }
    private void PumpMeasuredDocuments(int identity, UiHost host)
    {
        if (documentMeasurements.TryGetValue(identity, out var measurement) && measurement.Enabled)
            measurement.Invoke(DocumentsFor(identity), host, reload: false);
    }
    private void NoteMeasuredPaint(int identity, UiHost host, UiFrame frame)
    {
        if (documentMeasurements.TryGetValue(identity, out var measurement)) measurement.NotePaint(host, frame);
    }
    private IReadOnlyList<UiReloadReport> ReloadDocuments(int identity)
    {
        UiDocumentService docs = DocumentsFor(identity);
        return documentMeasurements.TryGetValue(identity, out var measurement) && measurement.Enabled
            ? measurement.Invoke(docs, previews[identity].Host, reload: true)! : docs.ReloadAll();
    }
    public object ReadFrameFacts(int? identity)
    {
        UiDocumentService? docs = null;
        if (identity.HasValue && previews.TryGetValue(identity.Value, out var preview))
            docs = preview.Page switch { IToolsDocumentPage p => p.Documents, UiPreviewInstance p => p.Documents, _ => null };
        bool sameTarget = workspace.SelectedHost == identity;
        return new { host = identity, documents = docs?.Snapshots.Select(SourceFacts).ToArray(),
            preview = ReadPreviewCapability(identity),
            window = ReadWindowLayout(identity),
            documentCalls = identity.HasValue && documentMeasurements.TryGetValue(identity.Value, out var calls) ? calls.Read() : null,
            diagnostics = sameTarget ? workspace.RetainedDiagnostics : null, selection = sameTarget ? workspace.ReadHighlight() : null,
            geometrySource = "original Host retained diagnostics / last draw selection; null means not sampled, never inferred" };
    }
    private UiReloadReport? lastSelectedDocumentReport;
    private long lastSelectedDocumentRevision = -1;
    private int? lastDocumentHost;
    private UiDocumentService DocumentsFor(int identity)
    {
        if (!previews.TryGetValue(identity, out var owned)) throw new RpcFault(-32011, "Unknown owned preview.");
        return owned.Page switch
        {
            IToolsDocumentPage builtIn => builtIn.Documents,
            UiPreviewInstance author when author.Documents != null => author.Documents,
            _ => throw new RpcFault(-32012, "This author did not register a document owner.")
        };
    }
    private object DocumentStatus(int identity)
    {
        UiDocumentService docs = DocumentsFor(identity);
        return new { docs.AutoWatch, docs.HasPending, docs.SchedulerState, docs.StatusRevision,
            sources = docs.Snapshots.Select(SourceFacts).ToArray(), reports = docs.Reports };
    }
    private static object SourceFacts(UiDocumentSnapshot source) => new
    {
        source.Source.Id, source.Source.Kind, source.Source.Path, source.Version,
        source.Watching, source.FailedVersion, source.UsesEmbeddedFallback, source.HasLastGood
    };
    private object LocateSource(int identity, string element)
        => DocumentsFor(identity).Snapshots.Select(source => source.Locate(element)).ToArray();
    private string DescribeSource(int identity, string element)
    {
        if (!previews.TryGetValue(identity, out var owned)
            || owned.Page is not IToolsDocumentPage && owned.Page is not UiPreviewInstance { Documents: not null })
            return "作者来源：未注册文档 owner";
        UiDocumentService docs = DocumentsFor(identity);
        var lines = new List<string>();
        var snapshots = docs.Snapshots;
        foreach (UiDocumentSnapshot snapshot in snapshots)
        {
            UiDocumentLocation location = snapshot.Locate(element);
            lines.Add((!snapshot.HasLastGood ? "尚无有效作者稿" : snapshot.UsesEmbeddedFallback ? "嵌入 fallback" : "外置作者文件") + " · " + snapshot.Source.Id
                + "\n" + snapshot.Source.Path + (location.Line > 0 ? ":" + location.Line + ":" + location.Column : "")
                + "\n" + location.Selector + " · " + location.Reason
                + "\n有效修订 " + snapshot.Version + "\nwatch " + snapshot.Watching
                + (snapshot.FailedVersion.Length > 0 ? " · 坏候选已拒绝，保留 last-good" : ""));
        }
        if (docs.LastReport is UiReloadReport report && (!report.Rejected || snapshots.Any(s => s.Source.Id == report.DocumentId && s.FailedVersion == report.Version)))
            lines.Add(report.ToString());
        return lines.Count == 0 ? "作者没有登记文档。" : string.Join("\n\n", lines);
    }
    private void ReloadSelectedDocuments()
    {
        int identity = workspace.SelectedHost ?? throw new InvalidOperationException("Select a preview first.");
        var reports = ReloadDocuments(identity);
        workspace.Report(string.Join("\n", reports.Select(report => report.ToString())));
        workspace.RefreshSource();
    }
    public void Tick()
    {
        RetireClosedWindowShells();
        workspace.Tick();
        int? selected = workspace.SelectedHost;
        if (!selected.HasValue || !previews.TryGetValue(selected.Value, out var owned)) return;
        UiDocumentService? docs = owned.Page switch { IToolsDocumentPage p => p.Documents, UiPreviewInstance p => p.Documents, _ => null };
        // O(1) retained report/status stamps, not a per-frame source/tree dump.
        UiReloadReport? report = docs?.LastReport;
        long revision = docs?.StatusRevision ?? -1;
        if (lastDocumentHost == selected && ReferenceEquals(report, lastSelectedDocumentReport) && lastSelectedDocumentRevision == revision) return;
        lastSelectedDocumentRevision = revision;
        lastDocumentHost = selected; lastSelectedDocumentReport = report;
        workspace.RefreshSource();
    }
}
