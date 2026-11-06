using FerriteLib.UiKit.Kernel;
using UnityEngine;
using Waylith;

namespace FerriteLib.UiKit.Tools.Native17;

/// <summary>The isolated runtime dispatches this normal OnGUI surface through the real game input backend.</summary>
public sealed class PreviewBehaviour : MonoBehaviour, IDisposable
{
    private ToolsApplication tools = null!;
    private UiHost shell = null!;
    private readonly VerseTextExecution shellExecution = new();
    private readonly Dictionary<int, VerseTextExecution> executions = new();
    private int active;
    private bool firstPaint;
    private EngineApplication app = null!;
    private bool failed;
    private readonly Dictionary<int, int> heights = new();
    private bool frameOptions;
    private int inspectorIdentity;
    private bool inspectorOpen = true;
    private int ShellHeight => (Screen.width < 720 ? 96 : 60) + (frameOptions ? 84 : 0);
    private bool InspectorVisible => inspectorOpen && Screen.width >= 720;
    private int PreviewWidth => InspectorVisible ? Screen.width - 420 : Screen.width;
    public UiHost? ActiveHost => tools.OwnedHosts.FirstOrDefault(h => h.Session.Identity == active);

    internal void Initialize(ToolsApplication tools, EngineApplication app, int initialHost, int inspectorIdentity, NativeFrameExporter exporter, string outputPath)
    {
        this.tools = tools;
        this.app = app;
        UiHost[] hosts = tools.OwnedHosts.ToArray();
        active = initialHost;
        this.inspectorIdentity = inspectorIdentity;
        var bindings = new UiBindings();
        bindings.BindValue<int>("page", () => active, SelectPreview);
        bindings.BindChoices<int>("pages", () =>
        {
            IReadOnlyList<UiHost> live = tools.OwnedHosts;
            var choices = live.Where(h => h.Session.Identity != inspectorIdentity).Select(h => new UiChoice<int>(tools.Workspace.TargetName(h.Session.Identity, h.Source), h.Session.Identity)).ToList();
            if (!live.Any(h => h.Session.Identity == active)) choices.Add(new UiChoice<int>("已关闭 Host " + active, active));
            return choices;
        });
        bindings.BindCommand("exit", () => app.Quit(0));
        bindings.BindValue<bool>("inspector-open", () => inspectorOpen, value => { inspectorOpen = value; bindings.NotifyChanged("inspector-open"); });
        bindings.BindReadOnly<bool>("frame-options", () => frameOptions, UiInvalidation.Structure);
        bindings.BindCommand("toggle-frame", () => { frameOptions = !frameOptions; bindings.NotifyChanged("frame-options"); });
        string framePath = outputPath;
        bindings.BindValue<string>("frame-path", () => framePath, path => framePath = path);
        bindings.BindCommand("export-frame", () => tools.Workspace.Execute(() => exporter.Request(framePath)));
        bindings.BindReadOnly<string>("frame-state", () => exporter.Summary);
        bindings.BindReadOnly<string>("status", () => tools.OwnedHosts.Any(h => h.Session.Identity == active)
            ? "真实 UiKit · 本机 1.7 · 隔离样例" : "已关闭 Host " + active + " · 请显式选择其他预览");
        // Primary: current real page. Secondary: switch page. Tertiary: explicit close.
        // UiTheme.Vanilla tokens, 12/6 spacing and 28px controls; no independent drawing or typography.
        const string xml = """
            <UiPage Schema="2" Source="coahuilite.ferritelib.uikit.tools/shell">
              <Column Id="shell" Padding="12" Gap="6">
               <Wrap Id="navigation" Padding="0" Gap="6" Cols="4" Breakpoint="720" NarrowCols="2">
                <Widget Id="pages" Kind="input/dropdown" Bind="page" OptionsBind="pages" Height="28" />
                <Widget Id="toggle-inspector" Kind="input/checkbox" Label="布局检查" Bind="inspector-open" Height="28" />
                <Widget Id="toggle-frame" Kind="input/button" Text="帧导出…" ActionBind="toggle-frame" Height="28" />
                <Widget Id="exit" Kind="input/button" Text="关闭预览" ActionBind="exit" Height="28" />
               </Wrap>
               <Row Id="frame-export" Padding="0" Gap="12" Height="36" VisibleBind="frame-options">
                <Widget Id="frame-path" Kind="input/text-field" Bind="frame-path" Live="true" Height="28" />
                <Widget Id="export-frame" Kind="input/button" Text="导出真实帧" ActionBind="export-frame" Width="120" Height="28" />
               </Row>
               <Widget Id="frame-state" Kind="text/wrapped" Bind="frame-state" Height="28" VisibleBind="frame-options" />
              </Column>
            </UiPage>
            """;
        shell = new UiHost("coahuilite.ferritelib.uikit.tools/shell", UiLayoutManifest.Parse(xml), bindings, UiTheme.Vanilla, new VerseTextMetrics(VerseFerriteTextMetrics.Instance), new LiteralTranslation());
        tools.Workspace.SelfHost = shell.Session.Identity;
        foreach (UiHost host in hosts) executions.Add(host.Session.Identity, new VerseTextExecution());
        tools.PreviewClosed += ReleasePreview;
        tools.PreviewSelector = SelectPreview;
        tools.InspectorSelector = enabled => { inspectorOpen = enabled; bindings.NotifyChanged("inspector-open"); return ReadViewport(); };
        tools.Workspace.SelectHost(active);
    }

    internal void SelectPreview(int identity)
    {
        if (identity == inspectorIdentity) throw new InvalidOperationException("The inspector is a sidebar, not a replacement preview.");
        if (!tools.OwnedHosts.Any(h => h.Session.Identity == identity)) throw new InvalidOperationException("Preview is closed.");
        active = identity;
        if (tools.Workspace.SelectedHost != identity) tools.Workspace.SelectHost(identity);
    }
    public object ReadViewport() => new { selectedHost = active, previewWidth = PreviewWidth,
        previewHeight = Math.Max(1, Screen.height - ShellHeight), inspectorRequested = inspectorOpen,
        inspectorVisible = InspectorVisible, reason = inspectorOpen && !InspectorVisible ? "inspector-hidden-below-720-window-width" : "" };

    // Called by the existing UnityRuntime.World GUI dispatcher; no Entry scene or Verse game loop.
    public void OnGUI()
    {
        if (shell == null || failed) return;
        try
        {
            shell.DrawFrame(new UiLayoutRect(0, 0, Screen.width, ShellHeight), shellExecution.CaptureFrame(), shellExecution);
            UiHost? host = ActiveHost;
            if (host == null) return; // Keep the closed identity visible; never choose another page implicitly.
            int availableHeight = Math.Max(1, Screen.height - ShellHeight);
            if (host.Source.EndsWith("/components", StringComparison.Ordinal) && (!heights.TryGetValue(active, out int oldHeight) || oldHeight != availableHeight))
            {
                host.SetLayoutInput("sample-scroll", new UiLayoutInput(height: availableHeight));
                heights[active] = availableHeight;
            }
            if (!executions.TryGetValue(active, out VerseTextExecution? execution))
                executions.Add(active, execution = new VerseTextExecution());
            host.DrawFrame(new UiLayoutRect(0, ShellHeight, PreviewWidth, availableHeight), execution.CaptureFrame(), execution);
            if (InspectorVisible)
            {
                UiHost inspector = tools.OwnedHosts.First(h => h.Session.Identity == inspectorIdentity);
                inspector.SetLayoutInput("inspector-node-scroll", new UiLayoutInput(height: Math.Min(240, availableHeight / 3)));
                inspector.DrawFrame(new UiLayoutRect(PreviewWidth, ShellHeight, 420, availableHeight), executions[inspectorIdentity].CaptureFrame(), executions[inspectorIdentity]);
            }
            if (Event.current?.rawType == EventType.Repaint && !firstPaint)
            {
                firstPaint = true;
                LocalUiBridge.Stage("first-real-uikit-repaint host=" + active + " definition=" + host.Observe(new UiObservationBudget(1)).Definition);
            }
        }
        catch (Exception error)
        {
            failed = true;
            LocalUiBridge.Stage("uikit-callback-failed " + error);
            app.Quit(1);
        }
    }
    public void Dispose()
    {
        StopAllCoroutines();
        tools.PreviewClosed -= ReleasePreview;
        tools.PreviewSelector = null;
        tools.InspectorSelector = null;
        shell?.Dispose(); shellExecution.Dispose();
        if (shell != null) tools.Workspace.UnregisterSelfHost(shell.Session.Identity);
        foreach (VerseTextExecution execution in executions.Values) execution.Dispose();
        executions.Clear();
    }
    private void ReleasePreview(int identity)
    {
        if (identity == inspectorIdentity) inspectorOpen = false;
        if (executions.Remove(identity, out VerseTextExecution? execution)) execution.Dispose();
        heights.Remove(identity);
    }
}

