using FerriteLib.UiKit.Kernel;
using UnityEngine;
using Waylith;
using System.Text.Json;
using System.Globalization;

namespace FerriteLib.UiKit.Tools.Native17;

/// <summary>The isolated runtime dispatches this normal OnGUI surface through the real game input backend.</summary>
public sealed partial class PreviewBehaviour : MonoBehaviour, IDisposable, IToolsStageEditor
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
    private bool stageOptions;
    private int ShellHeight => (Screen.width < 720 ? 132 : 60) + (frameOptions ? 84 : 0) + (stageOptions ? 156 : 0);
    private bool InspectorVisible => inspectorOpen && Screen.width >= 720;
    private int PreviewWidth => InspectorVisible ? Screen.width - 420 : Screen.width;
    public UiHost? ActiveHost => tools.OwnedHosts.FirstOrDefault(h => h.Session.Identity == active);
    internal VirtualStage? Stage { get; set; }

    internal void Initialize(ToolsApplication tools, EngineApplication app, int initialHost, int inspectorIdentity, NativeFrameExporter exporter, string outputPath)
    {
        this.tools = tools;
        this.app = app;
        UiHost[] hosts = tools.OwnedHosts.ToArray();
        active = initialHost;
        this.inspectorIdentity = inspectorIdentity;
        var bindings = new UiBindings();
        toolbarBindings = bindings;
        SynchronizeTargetEditor();
        if (Stage != null) Stage.TargetConfigured += OnTargetConfigured;
        tools.StageEditor = this;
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
        stageOptions = Stage?.Enabled == true;
        bindings.BindReadOnly<bool>("stage-options", () => stageOptions, UiInvalidation.Structure);
        bindings.BindCommand("toggle-stage", () => { stageOptions = !stageOptions; bindings.NotifyChanged("stage-options"); });
        string resolution = "1920x1080";
        bindings.BindChoices<string>("resolutions", () => Stage?.ResolutionChoices ?? Array.Empty<UiChoice<string>>());
        bindings.BindValue<string>("resolution", () => resolution, value => {
            resolution = value;
            string[] size = value.Split('x'); SetTargetText("target-width", size[0]); SetTargetText("target-height", size[1]);
        });
        bindings.BindValue<string>("target-width", () => targetWidth, value => SetTargetText("target-width", value));
        bindings.BindValue<string>("target-height", () => targetHeight, value => SetTargetText("target-height", value));
        bindings.BindValue<string>("ui-scale", () => uiScale, value => SetTargetText("ui-scale", value));
        bindings.BindCommand("apply-target", () => tools.Workspace.Execute(() => ApplyTarget()));
        bindings.BindCommand("view-fit", () => tools.Workspace.Execute(() => Stage!.View(JsonSerializer.SerializeToElement(new { mode = "Fit", panX = 0, panY = 0 }))));
        bindings.BindCommand("view-one", () => tools.Workspace.Execute(() => Stage!.View(JsonSerializer.SerializeToElement(new { mode = "OneToOne", panX = 0, panY = 0 }))));
        string panX = "0", panY = "0";
        bindings.BindValue<string>("pan-x", () => panX, value => panX = value);
        bindings.BindValue<string>("pan-y", () => panY, value => panY = value);
        bindings.BindCommand("pan", () => tools.Workspace.Execute(() => Stage!.View(JsonSerializer.SerializeToElement(new {
            panX = float.Parse(panX, CultureInfo.InvariantCulture), panY = float.Parse(panY, CultureInfo.InvariantCulture) }))));
        bindings.BindReadOnly<string>("stage-state", () => Stage?.Summary ?? "此宿主无舞台");
        bindings.BindReadOnly<string>("stage-notice", () => TargetEditorNotice);
        string framePath = outputPath;
        bindings.BindValue<string>("frame-path", () => framePath, path => framePath = path);
        bindings.BindCommand("export-frame", () => tools.Workspace.Execute(() => exporter.Request(framePath)));
        bindings.BindCommand("export-target", () => tools.Workspace.Execute(() => Stage!.Export(framePath, "Target")));
        bindings.BindReadOnly<string>("frame-state", () => exporter.Summary);
        bindings.BindReadOnly<string>("status", () => tools.OwnedHosts.Any(h => h.Session.Identity == active)
            ? "真实 UiKit · 本机 1.7 · 隔离样例" : "已关闭 Host " + active + " · 请显式选择其他预览");
        // Native FL XML, UiTheme.Vanilla, no web/Tailwind or independent token system.
        // Primary: real target and Apply. Secondary: Fit/1:1 and inspector. Tertiary: export/exit.
        // The existing 12/6 spacing, 28px controls and dark theme carry the hierarchy.
        const string xml = """
            <UiPage Schema="2" Source="coahuilite.ferritelib.uikit.tools/shell">
              <Column Id="shell" Padding="12" Gap="6">
               <Wrap Id="navigation" Padding="0" Gap="6" Cols="5" Breakpoint="720" NarrowCols="2">
                <Widget Id="pages" Kind="input/dropdown" Bind="page" OptionsBind="pages" Height="28" />
                <Widget Id="toggle-inspector" Kind="input/checkbox" Label="布局检查" Bind="inspector-open" Height="28" />
                <Widget Id="toggle-stage" Kind="input/button" Text="目标与观看…" ActionBind="toggle-stage" Height="28" />
                <Widget Id="toggle-frame" Kind="input/button" Text="帧导出…" ActionBind="toggle-frame" Height="28" />
                <Widget Id="exit" Kind="input/button" Text="关闭预览" ActionBind="exit" Height="28" />
               </Wrap>
               <Column Id="stage-controls" Padding="0" Gap="6" VisibleBind="stage-options">
                <Row Id="resolution-controls" Padding="0" Gap="6" Height="28">
                 <Widget Id="resolution-label" Kind="text/wrapped" Text="显示分辨率来源" Width="120" Height="28" />
                 <Widget Id="resolution" Kind="input/dropdown" Bind="resolution" OptionsBind="resolutions" Width="200" Height="28" />
                 <Widget Id="resolution-help" Kind="text/wrapped" Text="显示后端启动快照；不切换显示模式。自定义尺寸填写下一行。" Height="28" />
                </Row>
                <Row Id="target-controls" Padding="0" Gap="6" Height="28">
                 <Widget Id="target-label" Kind="text/wrapped" Text="目标稿 / UI" Width="120" Height="28" />
                 <Widget Id="target-width" Kind="input/text-field" Bind="target-width" Live="true" Width="96" Height="28" />
                 <Widget Id="target-height" Kind="input/text-field" Bind="target-height" Live="true" Width="96" Height="28" />
                 <Widget Id="ui-scale" Kind="input/text-field" Bind="ui-scale" Live="true" Width="72" Height="28" />
                 <Widget Id="apply-target" Kind="input/button" Text="应用目标" ActionBind="apply-target" Width="110" Height="28" />
                 <Widget Id="view-fit" Kind="input/button" Text="Fit" ActionBind="view-fit" Width="72" Height="28" />
                 <Widget Id="view-one" Kind="input/button" Text="1:1 像素" ActionBind="view-one" Width="96" Height="28" />
                </Row>
                <Row Id="pan-controls" Padding="0" Gap="6" Height="28">
                 <Widget Id="pan-label" Kind="text/wrapped" Text="观看平移 X / Y" Width="120" Height="28" />
                 <Widget Id="pan-x" Kind="input/text-field" Bind="pan-x" Width="96" Height="28" />
                 <Widget Id="pan-y" Kind="input/text-field" Bind="pan-y" Width="96" Height="28" />
                 <Widget Id="pan" Kind="input/button" Text="平移" ActionBind="pan" Width="72" Height="28" />
                 <Widget Id="stage-state" Kind="text/wrapped" Bind="stage-state" Height="28" />
                </Row>
                <Widget Id="stage-help" Kind="text/wrapped" Bind="stage-notice" Height="28" />
               </Column>
               <Row Id="frame-export" Padding="0" Gap="12" Height="36" VisibleBind="frame-options">
                <Widget Id="frame-path" Kind="input/text-field" Bind="frame-path" Live="true" Height="28" />
                <Widget Id="export-frame" Kind="input/button" Text="导出真实帧" ActionBind="export-frame" Width="120" Height="28" />
                <Widget Id="export-target" Kind="input/button" Text="导出干净目标" ActionBind="export-target" Width="120" Height="28" />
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
            void DrawOriginal(UiLayoutRect rect)
            {
                int budgetHeight = (int)rect.Height;
                if (host.Source.EndsWith("/components", StringComparison.Ordinal) && (!heights.TryGetValue(active, out int oldHeight) || oldHeight != budgetHeight))
                {
                    host.SetLayoutInput("sample-scroll", new UiLayoutInput(height: budgetHeight));
                    heights[active] = budgetHeight;
                }
                if (!executions.TryGetValue(active, out VerseTextExecution? execution))
                    executions.Add(active, execution = new VerseTextExecution());
                tools.DrawNativePreview(active, rect, execution.CaptureFrame(), execution);
            }
            if (Stage?.Enabled == true)
            {
                Stage.SetViewingArea(new Rect(0, ShellHeight, PreviewWidth, availableHeight));
                Stage.Draw(host, DrawOriginal);
            }
            else DrawOriginal(new UiLayoutRect(0, ShellHeight, PreviewWidth, availableHeight));
            if (InspectorVisible)
            {
                UiHost inspector = tools.OwnedHosts.First(h => h.Session.Identity == inspectorIdentity);
                inspector.SetLayoutInput("inspector-node-scroll", new UiLayoutInput(height: Math.Min(240, availableHeight / 3)));
                inspector.DrawFrame(new UiLayoutRect(PreviewWidth, ShellHeight, 420, availableHeight), executions[inspectorIdentity].CaptureFrame(), executions[inspectorIdentity]);
            }
            if (Event.current?.rawType == EventType.Repaint && !firstPaint)
            {
                firstPaint = true;
                LocalUiBridge.Stage("first-real-uikit-repaint host=" + active + " definition=" + host.DefinitionRevision);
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
        if (disposed) return;
        disposed = true;
        var errors = new List<Exception>();
        void Attempt(string step, Action action)
        { try { action(); } catch (Exception error) { errors.Add(new InvalidOperationException(step, error)); } }
        Attempt("stop-preview-coroutines", StopAllCoroutines);
        if (tools != null)
        {
            tools.PreviewClosed -= ReleasePreview;
            tools.PreviewSelector = null;
            tools.InspectorSelector = null;
            if (ReferenceEquals(tools.StageEditor, this)) tools.StageEditor = null;
        }
        if (Stage != null) Stage.TargetConfigured -= OnTargetConfigured;
        Attempt("dispose-toolbar-host", () => shell?.Dispose());
        Attempt("dispose-toolbar-execution", shellExecution.Dispose);
        if (shell != null && tools != null) tools.Workspace.UnregisterSelfHost(shell.Session.Identity);
        VerseTextExecution[] owned = executions.Values.ToArray();
        executions.Clear();
        foreach (VerseTextExecution execution in owned) Attempt("dispose-preview-execution", execution.Dispose);
        heights.Clear();
        if (errors.Count > 0) throw new AggregateException("Native preview cleanup incomplete.", errors);
    }
    private bool disposed;
    private void ReleasePreview(int identity)
    {
        if (identity == inspectorIdentity) inspectorOpen = false;
        heights.Remove(identity);
        if (executions.Remove(identity, out VerseTextExecution? execution)) execution.Dispose();
    }
}

