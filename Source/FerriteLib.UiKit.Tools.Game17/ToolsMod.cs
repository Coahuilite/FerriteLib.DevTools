using FerriteLib.UiKit.Kernel;
using UnityEngine;
using Verse;

namespace FerriteLib.UiKit.Tools.Game17;

public sealed class ToolsMod : Mod
{
    private readonly bool ready;
    private readonly string diagnostic;
    public ToolsMod(ModContentPack content) : base(content)
    {
        ready = FerriteLibVersion.Require(ToolsCompatibility.Minimum, ToolsCompatibility.Maximum, ToolsPage.Source, out diagnostic);
        if (ready)
        {
            try { ToolsCompatibility.RequireAssembly(typeof(UiHost).Assembly); }
            catch (NotSupportedException error) { ready = false; diagnostic = error.Message; }
        }
        if (!ready) return;
        LongEventHandler.ExecuteWhenFinished(() =>
        {
            var shortcut = new GameObject("FerriteLib.UiKit.Tools.Shortcut");
            UnityEngine.Object.DontDestroyOnLoad(shortcut);
            shortcut.AddComponent<ToolsShortcut>();
        });
    }
    public override string SettingsCategory() => "UiKit Tools";
    public override void DoSettingsWindowContents(Rect rect)
    {
        if (!ready) { Widgets.Label(rect, diagnostic); return; }
        // The vanilla Settings window only launches the lifetime-owned Tools window.
        // It retains no target connection, watcher, instrument or native editor after closing.
        if (Widgets.ButtonText(new Rect(rect.x, rect.y, 240, 32), "Open UiKit Tools · Ctrl+F8"))
        {
            if (!Find.WindowStack.Windows.OfType<ToolsWindow>().Any()) Find.WindowStack.Add(new ToolsWindow());
        }
    }
}

public sealed class ToolsShortcut : MonoBehaviour
{
    public void OnGUI()
    {
        Event e = Event.current;
        if (e == null || e.type != EventType.KeyDown || e.keyCode != KeyCode.F8 || !e.control) return;
        ToolsWindow? open = Find.WindowStack.Windows.OfType<ToolsWindow>().FirstOrDefault();
        if (open == null) Find.WindowStack.Add(new ToolsWindow()); else open.Close();
        e.Use();
    }
}

public sealed class ToolsWindow : Window
{
    private readonly ToolsWorkspace workspace = new(nativeSampling: true);
    private readonly ToolsPage page;
    private readonly VerseTextExecution execution = new();
    public override Vector2 InitialSize => new(1180, 800);
    public ToolsWindow()
    {
        doCloseX = true; draggable = true; resizeable = true; absorbInputAroundWindow = false;
        page = new ToolsPage(workspace, new VerseTextMetrics(VerseFerriteTextMetrics.Instance), new LiteralTranslation());
    }
    public override void DoWindowContents(Rect rect)
    {
        workspace.Tick();
        page.Host.DrawFrame(VerseUiExecution.Rect(rect), execution.CaptureFrame(), execution);
    }
    public override void PostClose()
    {
        page.Dispose(); workspace.Dispose(); execution.Dispose(); base.PostClose();
    }
}
