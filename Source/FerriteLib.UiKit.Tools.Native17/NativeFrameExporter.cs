using System.Collections;
using System.Text.Json;
using FerriteLib.UiKit.Kernel;
using FerriteLib.UiKit.Tools.Transport;
using RimWorldWaylith.Rendering;
using UnityEngine;
using Waylith;
using Waylith.Graphics;
using System.Diagnostics;
using UnityEngine.Experimental.Rendering;
using Waylith.Rendering;

namespace FerriteLib.UiKit.Tools.Native17;

// Delegates swapchain capture, synchronization/readback and PNG encoding to existing game APIs.
// No draw-call replay, copied renderer, pixel reconstruction or recording platform.
internal sealed class NativeFrameExporter : IRenderFeature, IDisposable, IToolsFrameExporter
{
    private readonly EngineApplication app;
    private readonly CameraTextureBaker baker;
    private readonly ScreenCaptureFeature capture;
    private readonly Func<IEnumerator, Coroutine> start;
    private readonly Action<Coroutine> stop;
    private readonly Func<UiHost?> activeHost;
    private readonly string game;
    private readonly string carrier;
    private readonly bool ownsBaker;
    internal Func<object?>? StageSource { get; set; }
    private Export? current;
    private bool disposed;

    internal NativeFrameExporter(EngineApplication app, Func<IEnumerator, Coroutine> start, Action<Coroutine> stop, Func<UiHost?> activeHost, string game, string carrier, CameraTextureBaker? sharedBaker = null)
    {
        this.app = app; this.start = start; this.stop = stop; this.activeHost = activeHost; this.game = game; this.carrier = carrier;
        ownsBaker = sharedBaker == null;
        baker = sharedBaker ?? new CameraTextureBaker(app.GraphicsDevice ?? throw new NotSupportedException("Frame export requires a real graphics device."),
            app.RenderContext ?? throw new NotSupportedException("Frame export requires a real window render context."));
        capture = new ScreenCaptureFeature(app, baker);
    }
    public bool IsActive => true;
    public IReadOnlyList<IRenderPass> Passes => capture.Passes; // Keeps the original post-backbuffer pass marker.
    public string Summary => current?.Status ?? "Ready";
    public bool IsTerminal => current != null && current.Status != "Queued";
    public bool Succeeded => current?.Status == "Completed";
    public object Read() => new
    {
        path = current?.Path, status = current?.Status ?? "Ready", reason = current?.Reason ?? "",
        engineFrame = current?.EngineFrame, host = current?.Host, hostFrame = current?.HostFrame,
        definition = current?.Definition, width = current?.Width, height = current?.Height,
        source = "real swapchain; ScreenCaptureFeature + CameraTextureBaker",
        nativeFocusName = GUI.GetNameOfFocusedControl(), keyboardControl = GUIUtility.keyboardControl,
        focusSource = "last native GUI callback; not an OS foreground-eligibility claim"
    };

    public object Request(string path)
    {
        if (disposed) throw new ObjectDisposedException(nameof(NativeFrameExporter));
        if (current?.Status == "Queued") throw new InvalidOperationException("A frame export is already pending.");
        string full = System.IO.Path.GetFullPath(path);
        if (File.Exists(full) || File.Exists(full + ".source.json")) throw new IOException("Frame export never overwrites an existing output. Choose a new path.");
        current = new Export(full);
        if (!capture.RequestCapture())
        { current.Status = "Unsupported"; current.Reason = "swapchain-transfer-readback-unavailable"; return Read(); }
        current.Routine = start(ExportAtEndOfFrame(current));
        return Read();
    }

    public object? CaptureFrame(in FrameTiming timing)
    {
        object? payload = capture.CaptureFrame(in timing);
        if (payload != null && current is { Status: "Queued" } pending)
        {
            pending.EngineFrame = timing.FrameNumber;
            UiHost? host = activeHost();
            // The UI feature has already sealed this frame. Read its identity counters only;
            // do not run widget observation/description after ImGuiHost.EndFrame.
            pending.Host = host?.Session.Identity; pending.HostFrame = host?.Session.Frame; pending.Definition = host?.DefinitionRevision;
            pending.Width = app.RenderContext!.Extent.Width; pending.Height = app.RenderContext.Extent.Height;
            pending.Stage = StageSource?.Invoke();
        }
        return payload;
    }
    public void OnRenderTargetRebuilt(IRenderTarget target) => capture.OnRenderTargetRebuilt(target);
    internal void RunEndOfFrame() => capture.RunEndOfFrame();
    internal void Tick()
    {
        if (current is { Status: "Queued" } pending && Stopwatch.GetTimestamp() >= pending.Deadline)
        {
            pending.Status = "Failed"; pending.Reason = "owner-deadline-before-completed-readback";
            if (pending.Routine != null) stop(pending.Routine);
        }
    }

    private IEnumerator ExportAtEndOfFrame(Export pending)
    {
        yield return new WaitForEndOfFrame();
        if (pending.Status != "Queued") yield break;
        try
        {
            if (!capture.TryReadScreen(out byte[] rgba, out int width, out int height))
            { pending.Status = "Failed"; pending.Reason = "completed-frame-readback-unavailable; no-image-written"; yield break; }
            // Existing public byte-array encoder; readback is already RGBA/top-down. No transient GPU texture.
            byte[] png = ImageConversion.EncodeArrayToPNG(rgba, GraphicsFormat.R8G8B8A8_UNorm, (uint)width, (uint)height);
            using (var output = new FileStream(pending.Path, FileMode.CreateNew, FileAccess.Write, FileShare.Read)) output.Write(png);
            pending.Width = width; pending.Height = height;
            using (var metadata = new FileStream(pending.Path + ".source.json", FileMode.CreateNew, FileAccess.Write, FileShare.Read))
                JsonSerializer.Serialize(metadata, new { gameBuild = File.ReadAllText(System.IO.Path.Combine(game, "Version.txt")).Trim(),
                    carrier, carrierModule = typeof(UiHost).Assembly.ManifestModule.ModuleVersionId,
                    profile = ToolsCompatibility.Profile, localModules = LocalNativeBuild.Modules,
                    background = app.Options.HideWindow, windowVisible = LocalUiBridge.WindowVisible(app),
                    renderer = "RimWorldWaylith.Imgui.ImGuiHost / ImGuiGuiBackend / ImGuiRenderFeature",
                    capture = "RimWorldWaylith.Rendering.ScreenCaptureFeature.TryReadScreen",
                    kind = "InspectionBackbuffer", stage = pending.Stage,
                    pending.EngineFrame, pending.Host, pending.HostFrame, pending.Definition, width, height,
                    semanticRevision = "separate; not inferred from this image", output = pending.Path }, RpcJson.Options);
            pending.Status = "Completed";
            LocalUiBridge.Stage("frame-exported " + pending.Path + " engine-frame=" + pending.EngineFrame);
        }
        catch (Exception error)
        { pending.Status = "Failed"; pending.Reason = error.GetType().Name + ": " + error.Message; LocalUiBridge.Stage("frame-export-failed " + pending.Reason); }
    }
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        if (current is { Status: "Queued" }) { current.Status = "Closed"; current.Reason = "preview-closed-before-export"; }
        var errors = new List<Exception>();
        try { capture.Dispose(); } catch (Exception error) { errors.Add(error); }
        if (ownsBaker)
            try { baker.Dispose(); } catch (Exception error) { errors.Add(error); }
        if (errors.Count > 0) throw new AggregateException("Frame exporter cleanup incomplete.", errors);
    }
    private sealed class Export
    {
        internal Export(string path) { Path = path; }
        internal string Path { get; }
        internal Coroutine? Routine { get; set; }
        internal long Deadline { get; } = Stopwatch.GetTimestamp() + 15 * Stopwatch.Frequency;
        internal string Status { get; set; } = "Queued";
        internal string Reason { get; set; } = "";
        internal int? EngineFrame { get; set; }
        internal int? Host { get; set; }
        internal long? HostFrame { get; set; }
        internal int? Definition { get; set; }
        internal int Width { get; set; }
        internal int Height { get; set; }
        internal object? Stage { get; set; }
    }
}
