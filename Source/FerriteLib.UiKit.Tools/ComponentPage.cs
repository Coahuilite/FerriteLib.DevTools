using System;
using System.Collections.Generic;
using FerriteLib.UiKit.Kernel;
using FerriteLib.UiKit.Kernel.Widgets;

namespace FerriteLib.UiKit.Tools;

/// <summary>Author-owned sample composition, not a copy of another consumer's UI.</summary>
public sealed class ComponentPage : IDisposable, IToolsDocumentPage
{
    private readonly UiBindings bindings = new();
    private readonly List<UiTreeRow> rows = new();
    private bool expanded;
    private bool enabled = true;
    private string choice = "balanced";
    private float level = 0.5f;
    private string text = "中文换行与输入 · author sample";
    private int activations;
    private string selected = "";

    public ComponentPage(ITextMetrics metrics, IUiTranslation translation, string? developmentDirectory = null, bool watch = false)
    {
        bindings.BindCommand("activate", () => { activations++; bindings.NotifyChanged("state"); });
        bindings.BindValue<bool>("enabled", () => enabled, value => enabled = value);
        bindings.BindValue<string>("choice", () => choice, value => choice = value);
        bindings.BindChoices<string>("choices", () => new[]
        {
            new UiChoice<string>("Quiet", "quiet"),
            new UiChoice<string>("Balanced", "balanced"),
            new UiChoice<string>("Bright", "bright")
        });
        bindings.BindValue<float>("level", () => level, value => level = value);
        bindings.BindValue<string>("text", () => text, value => text = value);
        bindings.BindReadOnly<string>("state", () => "Activations: " + activations + " · selected: " + selected);
        bindings.BindReadOnly<IReadOnlyList<UiTreeRow>>("rows", () => rows, UiInvalidation.Structure);
        bindings.BindAction<string>("pick-row", value => { selected = value; RebuildRows(); });
        bindings.BindAction<string>("disclose", value => { if (value == "parameters") { expanded = !expanded; RebuildRows(); } });
        RebuildRows();
        Host = new UiHost(ToolsPage.Source + "/components", UiLayoutManifest.Parse(ToolsPage.Embedded("Components.xml")),
            bindings, UiTheme.Vanilla, metrics, translation, UiStyleDocument.Parse(ToolsPage.Embedded("Style.xml")));
        Documents = new UiDocumentService(watch && developmentDirectory != null);
        if (developmentDirectory != null)
        {
            Documents.Add(new UiDocumentSource("components-page", UiDocumentKind.Layout, Path.Combine(developmentDirectory, "Components.xml")), ToolsPage.Embedded("Components.xml"));
            Documents.Add(new UiDocumentSource("components-style", UiDocumentKind.Style, Path.Combine(developmentDirectory, "Style.xml")), ToolsPage.Embedded("Style.xml"));
            Documents.Attach(Host, "components-page", "components-style");
        }
    }

    public UiHost Host { get; }
    public UiDocumentService Documents { get; }
    public string ModelSummary => "activations=" + activations + "; expanded=" + expanded + "; choice=" + choice
        + "; level=" + level + "; text=" + text + "; selected=" + selected;
    private void RebuildRows()
    {
        rows.Clear();
        rows.Add(new UiTreeRow("parameters", 0, "Sample parameters", expandable: true, expanded: expanded, selected: selected == "parameters"));
        if (expanded)
        {
            rows.Add(new UiTreeRow("sound", 1, "Sound", selected: selected == "sound"));
            rows.Add(new UiTreeRow("display", 1, "Display", selected: selected == "display"));
        }
        bindings.NotifyChanged("rows", "state");
    }
    private bool disposed;
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        var errors = new List<Exception>();
        try { Documents.Dispose(); } catch (Exception error) { errors.Add(error); }
        try { Host.Close(); } catch (Exception error) { errors.Add(error); }
        if (errors.Count > 0) throw new AggregateException("Component page cleanup incomplete for Host " + Host.Session.Identity, errors);
    }
}
