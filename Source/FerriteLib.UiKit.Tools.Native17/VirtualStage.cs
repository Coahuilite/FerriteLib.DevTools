using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using FerriteLib.UiKit.Kernel;
using FerriteLib.UiKit.Tools.Transport;
using RimWorld;
using RimWorldWaylith.Rendering;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityStubs.Gui;
using Verse;
using Waylith;
using Waylith.UnityCompat;

namespace FerriteLib.UiKit.Tools.Native17;

/// <summary>A real game GUI render target, composed once into the desktop. No copied layout or renderer.</summary>
internal sealed class VirtualStage : IToolsStage, IToolsCoordinateStage, IDisposable
{
    private readonly EngineApplication app;
    private readonly UnityRuntime runtime;
    private readonly CameraTextureBaker baker;
    private readonly ToolsApplication tools;
    private readonly NativeFrameExporter backbuffer;
    private readonly MethodInfo beginPass;
    private readonly object backend;
    private RenderTexture? target;
    private readonly Queue<object> costs = new();
    private int width = 1920, height = 1080;
    private float preference = 1, effectiveScale = 1;
    private string mode = "Fit", reason = "";
    private float panX, panY;
    private Rect viewingArea, displayed;
    private int targetRevision, viewRevision;
    private long targetFrame;
    private object? frameSource;
    private UiHost? lastHost;
    private int pendingHost, pendingTargetRevision;
    private long exportDeadline;
    private string? exportPath;
    private string exportStatus = "Ready", exportKind = "", exportReason = "";
    private bool disposed;
    private bool layoutChanged;
    private int appliedViewRevision = -1;
    private readonly Waylith.Resolution[] resolutions;
    private readonly UiChoice<string>[] resolutionChoices;
    private bool lastDrawClean;
    private int renderedTargetRevision = -1, renderedViewRevision = -1;
    internal IReadOnlyList<UiChoice<string>> ResolutionChoices => resolutionChoices;
    internal bool Enabled => target != null;
    internal event Action? TargetConfigured;
    internal (int Width, int Height, float Requested, float Effective, string Reason, int Revision) TargetConfiguration
        => (width, height, preference, effectiveScale, reason, targetRevision);
    internal const long MaximumColourBytes = 256L * 1024 * 1024;
    internal VirtualStage(EngineApplication app, UnityRuntime runtime, CameraTextureBaker baker,
        ToolsApplication tools, NativeFrameExporter backbuffer, object backend)
    {
        this.app = app; this.runtime = runtime; this.baker = baker; this.tools = tools; this.backbuffer = backbuffer; this.backend = backend;
        resolutions = EngineWindow.AvailableResolutions.ToArray();
        resolutionChoices = resolutions.GroupBy(r => (r.Width, r.Height)).Select(g => g.First())
            .OrderBy(r => r.Width).ThenBy(r => r.Height)
            .Select(r => new UiChoice<string>($"{r.Width} × {r.Height}", $"{r.Width}x{r.Height}")).ToArray();
        beginPass = backend.GetType().GetMethod("BeginPass", new[] { typeof(bool), typeof(Vector2) })
            ?? throw new NotSupportedException("Current ImGui backend lacks BeginPass(bool,Vector2), needed for stage input mapping.");
    }

    public object Read() => new
    {
        enabled = Enabled, targetRevision, viewRevision, targetFrame, lastDrawClean,
        windowShellContract = ToolsCompatibility.WindowShellContract,
        selectionOutlinePresentation = ToolsCompatibility.SelectionOutlinePresentation,
        coordinateHitTest = ToolsCompatibility.CoordinateHitTest,
        target = new { width, height, requestedUiScale = preference, effectiveUiScale = effectiveScale,
            dpi = Screen.dpi, dpiPolicy = "current ResolutionUtility / isolated Prefs.RespectSystemScaling", reason,
            logicalWidth = Mathf.RoundToInt(width / effectiveScale), logicalHeight = Mathf.RoundToInt(height / effectiveScale) },
        view = new { mode, panX, panY, area = Rectangle(viewingArea), displayed = Rectangle(displayed), targetPixelsPerDesktopPixel = displayed.width > 0 ? width / displayed.width : (float?)null,
            desktopPixelsPerWindowPointX = EngineWindow.WindowWidth > 0 ? (double)app.RenderContext!.Extent.Width / EngineWindow.WindowWidth : 1,
            desktopPixelsPerWindowPointY = EngineWindow.WindowHeight > 0 ? (double)app.RenderContext!.Extent.Height / EngineWindow.WindowHeight : 1 },
        resolutions = resolutions.Select(r => new { width = r.Width, height = r.Height, refreshRate = r.RefreshRate }).ToArray(),
        resolutionSource = "EngineWindow.AvailableResolutions (display-backend snapshot at stage creation); never switches a monitor mode; custom sizes allowed",
        gameResolutions = Screen.resolutions.Select(r => new { r.width, r.height }).ToArray(),
        gameResolutionLimit = "Screen.resolutions in windowed mode may contain only current window; not a complete inventory",
        resourceLimit = new { maximumTextureDimension = SystemInfo.maxTextureSize, maximumColourBytes = MaximumColourBytes,
            allocation = "real RenderTexture.Create; rejection retains previous target", gpu = SystemInfo.graphicsDeviceName },
        input = "desktop framebuffer -> displayed rectangle -> target pixels / effective UI scale -> original owner; inspector is outside target",
        frameSource, costs = costs.ToArray(), nativeInput = "physical keyboard / wheel / IME not verified"
    };

    private static object Rectangle(Rect rect) => new { x = rect.x, y = rect.y, width = rect.width, height = rect.height };
    private static int HitInteger(JsonElement p, string name)
        => p.ValueKind == JsonValueKind.Object && p.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number) ? number
            : throw new RpcFault(-32602, "Missing integer coordinate context: " + name);
    private static float HitNumber(JsonElement p, string name)
        => p.ValueKind == JsonValueKind.Object && p.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetSingle(out float number) && float.IsFinite(number) ? number
            : throw new RpcFault(-32602, "Missing finite desktop-framebuffer coordinate: " + name);
    private (object Result, UiHostObservation? Observation) QueryPoint(JsonElement p, bool select)
    {
        if (disposed) throw new ObjectDisposedException(nameof(VirtualStage));
        int identity = HitInteger(p, "host"), expectedTarget = HitInteger(p, "targetRevision"), expectedView = HitInteger(p, "viewRevision");
        float x = HitNumber(p, "x"), y = HitNumber(p, "y");
        object Unavailable(string state, string reason) => new { state, reason, observation = (object?)null,
            host = identity, targetRevision, viewRevision, imageSource = frameSource };
        if (!Enabled || frameSource == null || lastHost == null)
            return (Unavailable("NotSampled", "await-original-target-draw"), null);
        if (identity != lastHost.Session.Identity || expectedTarget != targetRevision || expectedView != viewRevision
            || renderedTargetRevision != targetRevision || renderedViewRevision != viewRevision)
            return (Unavailable("Stale", "target-or-view-context-differs; no redraw-or-retarget"), null);
        var desktop = new Vector2(x, y);
        if (!viewingArea.Contains(desktop) || !displayed.Contains(desktop))
            return (Unavailable("OutsideViewingArea", "point-is-outside-displayed-target-or-in-tools-area"), null);
        var pixels = new UiLayoutPoint((x - displayed.x) * width / displayed.width, (y - displayed.y) * height / displayed.height);
        var logical = new UiLayoutPoint(pixels.X / effectiveScale, pixels.Y / effectiveScale);
        if (select) tools.Workspace.PrepareCoordinateSelection(identity);
        UiHostObservation hit = tools.Workspace.HitTest(identity, logical);
        return (new { state = hit.Status.ToString(), hit.Reason, observation = hit,
            input = new { desktopFramebuffer = new UiLayoutPoint(x, y), targetPixels = pixels, windowLogical = logical },
            host = identity, targetRevision, viewRevision, imageSource = frameSource,
            coordinates = "one inverse view and effective UI scale; no page/scroll subtraction; original FL point query" }, hit);
    }
    public object HitTest(JsonElement p) => QueryPoint(p, select: false).Result;
    public object SelectAt(JsonElement p)
    {
        var hit = QueryPoint(p, select: true);
        bool selected = hit.Observation is { Status: UiObservationStatus.Sampled, Nodes.Count: 1 };
        if (selected) tools.Workspace.SelectHit(hit.Observation!);
        return new { hit = hit.Result, selected, selection = tools.Workspace.ReadHighlight() };
    }
    internal string Summary => Enabled ? $"已采用 {width} × {height} · 请求UI {preference:0.###}／有效 {effectiveScale:0.###} · {mode}" : "未启用独立舞台；应用目标参数以启用";

    public object Configure(JsonElement p)
    {
        if (disposed) throw new ObjectDisposedException(nameof(VirtualStage));
        int w = p.TryGetProperty("width", out var wv) ? wv.GetInt32() : width;
        int h = p.TryGetProperty("height", out var hv) ? hv.GetInt32() : height;
        float scale = p.TryGetProperty("uiScale", out var sv) ? sv.GetSingle() : preference;
        if (w < 1 || h < 1 || !float.IsFinite(scale) || scale <= 0)
            throw new ArgumentException("Positive integer target width/height and a finite positive UI scale are required; previous target retained.");
        if (w > SystemInfo.maxTextureSize || h > SystemInfo.maxTextureSize || (long)w * h * 4 > MaximumColourBytes)
            throw new ArgumentException("Target exceeds the reported GPU dimension or Tools colour-target byte limit; previous target retained.");
        if (Enabled && w == width && h == height && scale == preference) return Read();
        RenderTexture? candidate = null;
        try
        {
            if (target == null || w != width || h != height)
            {
                candidate = new RenderTexture(w, h, 0, GraphicsFormat.R8G8B8A8_UNorm, 1);
                if (!candidate.Create()) throw new NotSupportedException("Current backend could not create target texture; previous target retained.");
            }
            int oldWidth = Screen.width, oldHeight = Screen.height;
            float oldPreference = Prefs.UIScalePreference;
            try
            {
                runtime.ConfigureScreen(w, h);
                Prefs.UIScalePreference = scale;
                effectiveScale = Prefs.UIScale; // Current game rule, including DPI and minimum logical viewport.
            }
            finally { runtime.ConfigureScreen(oldWidth, oldHeight); Prefs.UIScalePreference = oldPreference; }
            if (candidate != null)
            {
                ReleaseTarget(); target = candidate; candidate = null;
            }
            width = w; height = h; preference = scale; targetRevision++;
            viewRevision++; UpdateDisplay();
            layoutChanged = true;
            reason = effectiveScale == scale * ResolutionUtility.DpiScale ? "" : "clamped by current ResolutionUtility.ResolveUIScale";
            frameSource = null;
            TargetConfigured?.Invoke();
            return Read();
        }
        finally { if (candidate != null) { candidate.Release(); UnityEngine.Object.DestroyImmediate(candidate); } }
    }

    public object View(JsonElement p)
    {
        string nextMode = p.TryGetProperty("mode", out var mv) ? mv.GetString() ?? "" : mode;
        float x = p.TryGetProperty("panX", out var xv) ? xv.GetSingle() : panX;
        float y = p.TryGetProperty("panY", out var yv) ? yv.GetSingle() : panY;
        if (nextMode is not ("Fit" or "OneToOne") || !float.IsFinite(x) || !float.IsFinite(y))
            throw new ArgumentException("mode must be Fit or OneToOne; pan values are finite desktop framebuffer pixels.");
        if (nextMode == mode && x == panX && y == panY) return Read();
        mode = nextMode; panX = x; panY = y; viewRevision++;
        UpdateDisplay();
        return Read();
    }

    internal void SetViewingArea(Rect rect)
    {
        if (viewingArea == rect) return;
        viewingArea = rect; viewRevision++; UpdateDisplay();
    }
    private void UpdateDisplay()
    {
        float factor = mode == "Fit" ? Math.Min(viewingArea.width / width, viewingArea.height / height) : 1;
        displayed = new Rect(viewingArea.x + (viewingArea.width - width * factor) / 2 + panX,
            viewingArea.y + (viewingArea.height - height * factor) / 2 + panY, width * factor, height * factor);
    }

    internal void Draw(UiHost host, Action<UiLayoutRect> originalDraw)
    {
        if (target == null) throw new InvalidOperationException("Configure the stage before drawing.");
        bool repaint = Event.current.rawType == EventType.Repaint;
        lastHost = host;
        if (appliedViewRevision != viewRevision || layoutChanged)
        {
            // Cancel through the original session. Never synthesize a drag commit at a remapped point.
            if (host.InputState.HasPointerCapture)
            {
                host.Session.Interactions.End(UiInteractionEnd.CaptureLost);
                if (host.Session.OwnedHotControl is UiControlKey key) host.Session.ReleaseHotControl(key);
            }
            if (layoutChanged && host.Session.OpenPopupId != null) host.Session.ClosePopup();
            appliedViewRevision = viewRevision; layoutChanged = false;
        }
        Vector2 desktopMouse = Event.current.mousePosition;
        bool overTarget = viewingArea.Contains(desktopMouse) && displayed.Contains(desktopMouse);
        Vector2 targetMouse = overTarget ? new Vector2((desktopMouse.x - displayed.x) * width / displayed.width,
            (desktopMouse.y - displayed.y) * height / displayed.height) : new Vector2(-1000000, -1000000);
        Matrix4x4 matrix = GUI.matrix;
        float2 desktopSize = ImGui.GetIO().DisplaySize;
        int oldWidth = Screen.width, oldHeight = Screen.height;
        int oldLogicalWidth = UI.screenWidth, oldLogicalHeight = UI.screenHeight;
        float oldPreference = Prefs.UIScalePreference;
        long started = Stopwatch.GetTimestamp();
        double drawMs = 0, bakeMs = 0;
        try
        {
            // Backend's own target path uses IO.DisplaySize to set the offscreen viewport/scissor.
            // Restore before the desktop is sealed; the original renderer owns all GPU commands.
            beginPass.Invoke(backend, new object[] { repaint, targetMouse });
            runtime.ConfigureScreen(width, height); Prefs.UIScalePreference = preference;
            UI.ApplyUIScale();
            if (repaint)
            {
                ImGui.GetIO().DisplaySize = new float2(width, height);
                ImGui.GetBackgroundDrawList().PushClipRect(new float2(0, 0), new float2(width, height), false);
                RenderTexture.active = target;
                GuiBackend.Current.FillRect(new Rect(0, 0, UI.screenWidth, UI.screenHeight), new UnityEngine.Color(.055f, .06f, .065f, 1));
            }
            bool cleanDraw = repaint && exportStatus == "Queued" && pendingHost == host.Session.Identity && pendingTargetRevision == targetRevision;
            // Scope the real draw, not the later readback. Original selection/mount facts still update.
            using (cleanDraw ? tools.Workspace.SuppressTargetAnnotations(host.Session.Identity) : null)
                originalDraw(new UiLayoutRect(0, 0, UI.screenWidth, UI.screenHeight));
            drawMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            if (repaint)
            {
                long bakeStarted = Stopwatch.GetTimestamp();
                RenderTexture.active = null; // Original backend bakes the very same draw walk.
                bakeMs = Stopwatch.GetElapsedTime(bakeStarted).TotalMilliseconds;
                ImGui.GetBackgroundDrawList().PopClipRect();
                targetFrame++;
                lastDrawClean = cleanDraw;
                renderedTargetRevision = targetRevision; renderedViewRevision = viewRevision;
                frameSource = new { host = host.Session.Identity, session = tools.SessionId, hostFrame = host.Session.Frame,
                    definition = host.DefinitionRevision, targetFrame, targetRevision, viewRevision,
                    annotationPresentation = cleanDraw ? "clean-target-draw; selected ink and Tools overlay suppressed" : "original inspection presentation",
                    preview = tools.ReadPreviewCapability(host.Session.Identity),
                    width, height, effectiveUiScale = effectiveScale, measurement = "real Verse metrics / current game ImGui backend" };
                ExportTargetIfPending(host);
            }
        }
        finally
        {
            RenderTexture.active = null;
            ImGui.GetIO().DisplaySize = desktopSize;
            runtime.ConfigureScreen(oldWidth, oldHeight); Prefs.UIScalePreference = oldPreference;
            GUI.matrix = matrix;
            UI.screenWidth = oldLogicalWidth; UI.screenHeight = oldLogicalHeight;
            beginPass.Invoke(backend, new object[] { repaint, desktopMouse });
        }
        long composed = Stopwatch.GetTimestamp();
        if (repaint)
        {
            GUI.BeginGroup(viewingArea);
            try { GUI.DrawTexture(new Rect(displayed.x - viewingArea.x, displayed.y - viewingArea.y, displayed.width, displayed.height), target, ScaleMode.StretchToFill); }
            finally { GUI.EndGroup(); }
            if (costs.Count == 64) costs.Dequeue();
            costs.Enqueue(new { targetFrame, drawIncludingPrepareArrangeMs = drawMs, offscreenBakeAndGpuWaitMs = bakeMs,
                desktopComposeCpuMs = Stopwatch.GetElapsedTime(composed).TotalMilliseconds,
                prepareArrangeDraw = "use original Host timing instrument for available sublayers; not FPS", gpuMs = (double?)null });
        }
    }

    public object Export(string path, string kind)
    {
        if (!Enabled) throw new InvalidOperationException("No configured stage.");
        if (kind is not ("Target" or "Inspection")) throw new ArgumentException("kind must be Target or Inspection.");
        if (exportStatus == "Queued") throw new InvalidOperationException("A stage export is pending.");
        if (kind == "Inspection")
        {
            exportKind = kind;
            return backbuffer.Request(path);
        }
        if (lastHost?.Session.IsActive != true || frameSource == null) throw new InvalidOperationException("Wait for an actual target frame before exporting.");
        if (ToolsCompatibility.SelectionOutlinePresentation == 0 && (tools.Workspace.Outline || tools.Workspace.ReadHighlight() != null))
            throw new NotSupportedException("Clean target export needs the original FL draw annotations to be disabled without losing selection facts; this carrier has no separate annotation presentation port.");
        string full = Path.GetFullPath(path);
        if (File.Exists(full) || File.Exists(full + ".source.json")) throw new IOException("Exports never overwrite existing files.");
        exportKind = kind; exportPath = full; exportStatus = "Queued"; exportReason = "";
        pendingHost = lastHost.Session.Identity; pendingTargetRevision = targetRevision;
        exportDeadline = Stopwatch.GetTimestamp() + 15 * Stopwatch.Frequency;
        return ExportState();
    }
    public object ExportState() => exportKind == "Inspection" ? backbuffer.Read()
        : new { kind = exportKind, path = exportPath, status = exportStatus, reason = exportReason };
    private void ExportTargetIfPending(UiHost host)
    {
        if (exportStatus != "Queued" || target == null || exportPath == null) return;
        if (tools.IsWindowShellClosed(host.Session.Identity))
        { exportStatus = "Closed"; exportReason = "window-shell-closed-during-requested-draw"; return; }
        if (pendingHost != host.Session.Identity || pendingTargetRevision != targetRevision)
        { exportStatus = "Closed"; exportReason = "requested-target-or-configuration-changed; not-retargeted"; return; }
        long started = Stopwatch.GetTimestamp();
        try
        {
            if (!baker.TryReadPixels(target, out byte[] rgba)) throw new NotSupportedException("Original backend target readback unavailable.");
            byte[] png = ImageConversion.EncodeArrayToPNG(rgba, GraphicsFormat.R8G8B8A8_UNorm, (uint)width, (uint)height);
            using (var file = new FileStream(exportPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read)) file.Write(png);
            using (var file = new FileStream(exportPath + ".source.json", FileMode.CreateNew, FileAccess.Write, FileShare.Read))
                JsonSerializer.Serialize(file, new { kind = "Target", clean = true, frameSource,
                    authorAndGeometry = tools.ReadFrameFacts(host.Session.Identity),
                    annotationPolicy = "same draw walk; selection scope and Tools-owned diagnostic overlay handled independently",
                    stage = Read(), gameBuild = LocalNativeBuild.Version, localModules = LocalNativeBuild.Modules,
                    carrierModule = typeof(UiHost).Assembly.ManifestModule.ModuleVersionId,
                    background = app.Options.HideWindow, visible = LocalUiBridge.WindowVisible(app), focused = app.Window.IsFocused,
                    exportCpuAndGpuWaitMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds }, RpcJson.Options);
            exportStatus = "Completed";
        }
        catch (Exception error) { exportStatus = "Failed"; exportReason = error.GetType().Name + ": " + error.Message; }
    }
    private void ReleaseTarget()
    {
        if (target == null) return;
        baker.ReleaseTarget(target); target.Release(); UnityEngine.Object.DestroyImmediate(target); target = null;
    }
    internal void Tick()
    {
        if (exportStatus != "Queued") return;
        if (!tools.OwnedHosts.Any(h => h.Session.Identity == pendingHost && h.Session.IsActive))
        { exportStatus = "Closed"; exportReason = "requested-host-closed"; }
        else if (Stopwatch.GetTimestamp() >= exportDeadline)
        { exportStatus = "Failed"; exportReason = "owner-deadline-before-target-frame"; }
    }
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        if (exportStatus == "Queued") { exportStatus = "Closed"; exportReason = "stage-closed-before-target-frame"; }
        var errors = new List<Exception>();
        if (target is RenderTexture owned)
        {
            target = null;
            try { baker.ReleaseTarget(owned); } catch (Exception error) { errors.Add(error); }
            try { owned.Release(); } catch (Exception error) { errors.Add(error); }
            try { UnityEngine.Object.DestroyImmediate(owned); } catch (Exception error) { errors.Add(error); }
        }
        costs.Clear();
        if (errors.Count > 0) throw new AggregateException("Stage target cleanup incomplete.", errors);
        LocalUiBridge.Stage("virtual-stage-released-own-target-and-pending-export");
    }
}
