using FerriteLib.UiKit.Kernel;
using FerriteLib.UiKit.Tools.Transport;

namespace FerriteLib.UiKit.Tools;

public sealed partial class ToolsApplication
{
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
        UiDocumentService docs = DocumentsFor(identity);
        var reports = docs.ReloadAll();
        workspace.Report(string.Join("\n", reports.Select(report => report.ToString())));
        workspace.RefreshSource();
    }
    public void Tick()
    {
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
