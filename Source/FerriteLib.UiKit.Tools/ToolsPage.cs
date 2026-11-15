using System;
using System.Globalization;
using System.IO;
using FerriteLib.UiKit.Kernel;
using FerriteLib.UiKit.Kernel.Widgets;

namespace FerriteLib.UiKit.Tools;

/// <summary>The formal Tools page, reused by game wrappers and author previews.</summary>
public sealed partial class ToolsPage : IDisposable, IToolsDocumentPage
{
    public const string Source = "coahuilite.ferritelib.uikit.tools";
    private readonly UiBindings bindings = new();
    private readonly UiDocumentService documents;
    private bool disposed;
    private bool instrumentsOpen, exportOpen, documentsOpen;

    public ToolsPage(ToolsWorkspace workspace, ITextMetrics metrics, IUiTranslation translation,
        string? developmentDirectory = null, bool watch = false)
        : this(workspace, metrics, translation, developmentDirectory, watch, false) { }
    public ToolsPage(ToolsWorkspace workspace, ITextMetrics metrics, IUiTranslation translation,
        string? developmentDirectory, bool watch, bool inspector)
    {
        Workspace = workspace;
        documents = new UiDocumentService(watch && developmentDirectory != null);
        bindings.BindReadOnly<string>("selection", () => workspace.Selection);
        bindings.BindReadOnly<string>("notice", () => workspace.Notice);
        bindings.BindReadOnly<bool>("has-notice", () => workspace.Notice.Length > 0, UiInvalidation.Structure);
        bindings.BindReadOnly<string>("reading", () => workspace.ReadingSummary);
        bindings.BindReadOnly<string>("details", () => workspace.NodeDetails);
        bindings.BindReadOnly<string>("layout-details", () => workspace.LayoutDetails);
        bindings.BindReadOnly<string>("author-source", () => workspace.SourceSummary);
        bindings.BindReadOnly<string>("highlight", () => workspace.HighlightSummary);
        bindings.BindCommand("reload-author", () => workspace.Execute(() => workspace.ReloadAuthor?.Invoke()));
        bindings.BindValue<bool>("technical-details", () => workspace.TechnicalDetails, value => { workspace.TechnicalDetails = value; bindings.NotifyChanged("details", "technical-details"); }, UiInvalidation.Structure);
        bindings.BindReadOnly<string>("results", () => workspace.ResultSummary);
        bindings.BindReadOnly<string>("sampling", () => workspace.SamplingSummary);
        bindings.BindReadOnly<string>("sample-details", () => workspace.SampleDetails);
        bindings.BindReadOnly<bool>("has-target", () => workspace.HasTarget, UiInvalidation.Structure);
        bindings.BindReadOnly<bool>("no-target", () => !workspace.HasTarget, UiInvalidation.Structure);
        bindings.BindReadOnly<string>("target-source", () => workspace.TargetSource);
        bindings.BindValue<int>("target", () => workspace.SelectedHost ?? -1, value => { if (value >= 0) workspace.SelectHost(value); });
        bindings.BindChoices<int>("target-choices", () => workspace.TargetChoices);
        bindings.BindReadOnly<bool>("instruments-open", () => workspace.HasTarget && instrumentsOpen, UiInvalidation.Structure);
        bindings.BindReadOnly<bool>("export-open", () => exportOpen, UiInvalidation.Structure);
        bindings.BindReadOnly<bool>("documents-open", () => documentsOpen, UiInvalidation.Structure);
        bindings.BindCommand("toggle-instruments", () => { instrumentsOpen = !instrumentsOpen; bindings.NotifyChanged("instruments-open"); });
        bindings.BindCommand("toggle-export", () => { exportOpen = !exportOpen; bindings.NotifyChanged("export-open"); });
        bindings.BindCommand("toggle-documents", () => { documentsOpen = !documentsOpen; bindings.NotifyChanged("documents-open"); });
        bindings.BindReadOnly<string>("cost", () => workspace.CostSummary);
        bindings.BindReadOnly<bool>("owner-timing-supported", () => ToolsCompatibility.OwnerSamplingVersion == 1, UiInvalidation.Structure);
        bindings.BindReadOnly<string>("owner-timing", () => workspace.OwnerStatsSummary);
        bindings.BindValue<string>("owner-calls", () => workspace.OwnerSampleCalls, value => workspace.OwnerSampleCalls = value);
        bindings.BindCommand("owner-timing-read", () => workspace.Execute(() => workspace.ReadOwnerStats()));
        bindings.BindCommand("owner-timing-request", () => workspace.Execute(() =>
            workspace.QueueOwnerStats(Guid.NewGuid().ToString("N"), int.Parse(workspace.OwnerSampleCalls, CultureInfo.InvariantCulture))));
        bindings.BindCommand("owner-timing-stop", () => workspace.Execute(() => workspace.QueueOwnerStats(Guid.NewGuid().ToString("N"), null)));
        bindings.BindCommand("owner-timing-operate", () => workspace.Execute(() =>
        {
            if (workspace.Access != UiToolAccess.Operate || workspace.ConnectionState != "Connected")
                workspace.Connect(workspace.SelectedHost ?? throw new InvalidOperationException("Select a target first."), UiToolAccess.Operate);
            workspace.ReadOwnerStats();
        }));
        bindings.BindReadOnly<string>("cost-details", () => workspace.CostDetails);
        bindings.BindValue<string>("cost-passes", () => workspace.CostPasses, value => workspace.CostPasses = value);
        bindings.BindCommand("cost-read", () => workspace.Execute(() => workspace.ReadCostSample()));
        bindings.BindCommand("cost-request", () => workspace.Execute(() =>
            workspace.QueueCostSample(Guid.NewGuid().ToString("N"), int.Parse(workspace.CostPasses, CultureInfo.InvariantCulture))));
        bindings.BindCommand("cost-operate", () => workspace.Execute(() =>
        {
            workspace.Connect(workspace.SelectedHost ?? throw new InvalidOperationException("Select a target first."), UiToolAccess.Operate);
            workspace.ReadCostSample();
        }));
        bindings.BindValue<bool>("outline", () => workspace.Outline, value => workspace.Execute(() => workspace.SetOutline(value)));
        bindings.BindCommand("sample-one", () => workspace.Execute(() => workspace.BeginSample(1)));
        bindings.BindCommand("sample-32", () => workspace.Execute(() => workspace.BeginSample(32)));
        bindings.BindCommand("sample-stop", workspace.StopSample);
        bindings.BindCommand("disconnect", workspace.Disconnect);
        bindings.BindReadOnly<System.Collections.Generic.IReadOnlyList<UiTreeRow>>("targets", () => workspace.Targets, UiInvalidation.Structure);
        bindings.BindReadOnly<System.Collections.Generic.IReadOnlyList<UiTreeRow>>("nodes", () => workspace.Nodes, UiInvalidation.Structure);
        bindings.BindAction<string>("select-target", key => workspace.SelectHost(int.Parse(key, CultureInfo.InvariantCulture)));
        bindings.BindAction<string>("select-node", key => workspace.Execute(() => workspace.SelectNode(key)));
        bindings.BindCommand("refresh", () => workspace.RefreshTargets());
        bindings.BindCommand("read", () => workspace.Execute(() => workspace.Read()));
        bindings.BindCommand("read-subtree", () => workspace.Execute(() => workspace.Read(
            workspace.SelectedNode.Length > 0 ? workspace.SelectedNode : throw new InvalidOperationException("先选择节点。"))));
        bindings.BindValue<string>("export-path", () => workspace.ExportPath, path => workspace.ExportPath = path);
        bindings.BindCommand("export", () => workspace.Execute(() => workspace.Export(workspace.ExportPath)));
        bindings.BindCommand("reload", () => workspace.Execute(() => workspace.Report(string.Join("\n", documents.ReloadAll().Select(report => report.ToString())))));
        BindDevelopmentActions(bindings);
        string documentName = inspector ? "Inspector.xml" : "Tools.xml";
        Host = new UiHost(inspector ? Source + "/inspector" : Source, UiLayoutManifest.Parse(Embedded(documentName)), bindings,
            UiTheme.Vanilla, metrics, translation, UiStyleDocument.Parse(Embedded("Style.xml")));
        workspace.SelfHost = Host.Session.Identity;
        if (developmentDirectory != null)
        {
            documents.Add(new UiDocumentSource("tools-page", UiDocumentKind.Layout,
                Path.Combine(developmentDirectory, documentName)), Embedded(documentName));
            documents.Add(new UiDocumentSource("tools-style", UiDocumentKind.Style,
                Path.Combine(developmentDirectory, "Style.xml")), Embedded("Style.xml"));
            documents.Attach(Host, "tools-page", "tools-style");
        }
        Workspace.Changed += OnChanged;
        workspace.RefreshTargets();
    }

    public UiHost Host { get; }
    public ToolsWorkspace Workspace { get; }
    public UiDocumentService Documents => documents;
    private void OnChanged() => bindings.NotifyChanged("selection", "notice", "has-notice", "reading", "details", "layout-details", "author-source", "highlight", "results", "targets", "nodes", "sampling", "outline", "sample-details", "cost", "cost-details", "has-target", "no-target", "target", "target-choices", "target-source", "instruments-open");
    partial void BindDevelopmentActions(UiBindings owner);
    public static string Embedded(string file)
    {
        using Stream stream = typeof(ToolsPage).Assembly.GetManifestResourceStream("FerriteLib.UiKit.Tools.Xml." + file)
            ?? throw new InvalidOperationException("Missing Tools document: " + file);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        Workspace.Changed -= OnChanged;
        var errors = new List<Exception>();
        try { documents.Dispose(); } catch (Exception error) { errors.Add(error); }
        try { Host.Close(); } catch (Exception error) { errors.Add(error); }
        Workspace.UnregisterSelfHost(Host.Session.Identity);
        if (errors.Count > 0) throw new AggregateException("Tools page cleanup incomplete for Host " + Host.Session.Identity, errors);
    }
}
