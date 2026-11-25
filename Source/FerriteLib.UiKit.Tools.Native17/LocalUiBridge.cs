using System.Reflection;
using System.Formats.Tar;
using System.Xml.Linq;
using Brutal.Numerics;
using FerriteLib.UiKit.Kernel;
using FerriteLib.UiKit.Tools.Transport;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityStubs.Gui;
using Waylith;
using Waylith.Assets;
using Waylith.Rendering;
using Waylith.UnityCompat;
using RimWorldWaylith.Rendering;
using System.Text.Json;

namespace FerriteLib.UiKit.Tools.Native17;

// Fixed-build UI assembly only. No game Bootstrap, world/map, Config or save initialization.
internal sealed class LocalUiBridge : IDisposable
{
    private readonly EngineApplication app;
    private UnityRuntime runtime = null!;
    private object host = null!;
    private object dispatch = null!;
#if WAYLITH_WINDOWING
    private NativeInputFrame? nativeInput;
#else
    private object? inputBridge;
#endif
    private MethodInfo draw = null!;
    private MethodInfo input = null!;
    private object? ime = null;
    private MethodInfo imeBegin = null!;
    private ToolsApplication? tools;
    private GameObject? surface;
    private PreviewBehaviour? behaviour;
    private JsonRpcStream? rpc;
    private LocalPipeTransport? pipe;
    private bool featureOwnsHost;
    private bool assetsMounted;
    private NativeFrameExporter? frameExporter;
    private CameraTextureBaker? uiBaker;
    private VirtualStage? virtualStage;
    private bool exitAfterExport;
    private bool previousEndOfFrameDrive;
    private bool endOfFrameDriveChanged;
    private bool disposed;

    internal static int Run(string[] args, string game, string input, string state, TextWriter output)
    {
        Stage("constructing-independent-engine");
        Waylith.Logging.FileLog.SetDirectory(state);
        int width = ReadExtent(args, "--width", 1120, 320);
        int height = ReadExtent(args, "--height", 760, 240);
        int result = 1;
        var errors = new List<Exception>();
        EngineApplication? app = null;
        LocalUiBridge? bridge = null;
        try
        {
            var options = new EngineApplicationOptions
            {
                Title = "FerriteLib UiKit Tools · local 1.7 preview", InitialWindowSize = new int2(width, height),
#if WAYLITH_WINDOWING
                WrapMainWindowHandler = inner => (Waylith.Windowing.IWindowHandler)Activator.CreateInstance(Assembly.Load("RimWorld").GetType("RimWorldWaylith.WindowInputBridge", true)!, inner)!,
#endif
                HideWindow = args.Contains("--background"),
                ShowCrashDialog = false, EnableVideoDecode = false, AudioBackend = null
            };
#if WAYLITH_WINDOWING
            result = EngineApplication.Run(options, engine =>
            {
                bridge = new LocalUiBridge(engine);
                bridge.Initialize(args, game, input, state, output);
            });
#else
            app = new EngineApplication(options);
            bridge = new LocalUiBridge(app);
            bridge.Initialize(args, game, input, state, output);
            result = app.RunLoop();
#endif
        }
        catch (Exception error) { errors.Add(error); }
        finally
        {
            try { bridge?.Dispose(); } catch (Exception error) { errors.Add(error); }
            try { app?.Dispose(); } catch (Exception error) { errors.Add(error); }
        }
        if (errors.Count > 0) throw new AggregateException("Independent UI run/cleanup failed; original and cleanup causes retained.", errors);
        Stage("independent-engine-exited-and-dispose-returned");
        return result;
    }

    internal static bool WindowVisible(EngineApplication app) =>
#if WAYLITH_WINDOWING
        app.Window.IsVisible;
#else
        app.Window.Visible;
#endif

    private LocalUiBridge(EngineApplication app) { this.app = app; }
    private static int ReadExtent(string[] args, string name, int fallback, int minimum)
    {
        if (!args.Contains(name)) return fallback;
        if (!int.TryParse(Program.Argument(args, name), out int value) || value < minimum || value > 4096)
            throw new ArgumentException(name + " must be in [" + minimum + ",4096].");
        return value;
    }
    private void Initialize(string[] args, string game, string inputPath, string state, TextWriter output)
    {
        Stage("engine-window-and-vulkan");
        runtime = new UnityRuntime(app.Runtime);
        runtime.App.ProductName = "FerriteLib UiKit Tools";
        runtime.App.Version = "0.1.0";
        runtime.App.IsEditor = false;
        runtime.App.TargetFrameRate = 60;
        runtime.App.RunInBackground = true;
        runtime.ConfigurePaths(Path.Combine(game, "RimWorld_Data"), state, state, state, state);
        Verse.Prefs.UseDefaultsWithoutFile();
        Verse.UnityData.CopyUnityData(); // Public resource/main-thread qualification; isolated paths above.
        RuntimeShaderCompiler.ConfigureCacheDirectory(Path.Combine(state, "ShaderCache"));
        Stage("isolated-ui-runtime-paths");
        if (AssetPackBoot.Open(runtime.App.DataPath, app.Options.CommandLineAccessor, Path.Combine(game, "Assets.zip")) == null)
            throw new NotSupportedException("Local game Assets.zip cannot be mounted; no default-font substitute is accepted.");
        assetsMounted = true;
        foreach (string font in new[] { "Calibri_tiny.TTF", "Arial_small.ttf", "Arial_medium.ttf" })
            if (!ContentPack.TryReadFile(Path.Combine(runtime.App.DataPath, "Resources", "Fonts", font), out _) && !File.Exists(Path.Combine(runtime.App.DataPath, "Resources", "Fonts", font)))
                throw new NotSupportedException("Required real game font is unavailable: " + font);
        ShaderSourceLoader.RegisterShaderSourceDirectory(Path.Combine(game, "Rendering", "Shaders"));
        Stage("game-assets-fonts-and-shaders-local-only");
        Assembly ui = Assembly.Load("RimWorld");
        Stage("local-ui-assembly " + ui.FullName + " mvid=" + ui.ManifestModule.ModuleVersionId);
        host = Activator.CreateInstance(ui.GetType("RimWorldWaylith.Imgui.ImGuiHost", true)!,
#if WAYLITH_WINDOWING
            app.GraphicsDevice!, app.RenderContext!,
#else
            app,
#endif
            app.RenderContext!.FramesInFlight + 2)!;
        Stage("real-imgui-host");
        Type backendType = ui.GetType("RimWorldWaylith.Imgui.ImGuiGuiBackend", true)!;
        uiBaker = new CameraTextureBaker(app.GraphicsDevice!, app.RenderContext!);
        object backend = Activator.CreateInstance(backendType, host, uiBaker)!;
        GuiBackend.Current = (IGuiBackend)backend;
        InitializeUiLanguage(game, ToolsApplication.StartupLanguage(args));
        TextMeshProBackend.Current = (ITextMeshProBackend)host.GetType().GetProperty("TmpFontBackend")!.GetValue(host)!;
        Type dispatchType = ui.GetType("RimWorldWaylith.Imgui.ImguiDispatch", true)!;
#if WAYLITH_WINDOWING
        nativeInput = new NativeInputFrame((RimWorldWaylith.Imgui.ImGuiHost)host);
#endif
        dispatch = Activator.CreateInstance(dispatchType,
#if WAYLITH_WINDOWING
            new object?[] { backend, (Func<Vector2>)nativeInput!.ReadPointer, null }
#else
            backend
#endif
        )!;
        draw = dispatchType.GetMethod("Draw")!;
        input = dispatchType.GetMethod("DispatchInput")!;
        // Existing bridge owns GLFW→Unity events. It is local to this disposable app/window.
#if WAYLITH_WINDOWING
        Type imeType = ui.GetType("RimWorldWaylith.TextInputBridge", true)!;
#else
        inputBridge = Activator.CreateInstance(ui.GetType("RimWorldWaylith.GlfwInputBridge", true)!, app)!;
        Type imeType = ui.GetType("RimWorldWaylith.WindowsImeBridge", true)!;
        ime = Activator.CreateInstance(imeType, app.Window)!;
        imeType.GetField("Current", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, ime);
#endif
        imeBegin = imeType.GetMethod("BeginFrame")!;
        Stage("real-backend-input-and-ime");
        tools = new ToolsApplication(args, inputPath, new VerseTextMetrics(VerseFerriteTextMetrics.Instance), new LiteralTranslation(), native: true);
        tools.Open("tools.components"); int componentHost = tools.LastOpenedHost;
        tools.Open("tools.workspace"); int workspaceHost = tools.LastOpenedHost;
        tools.Open("tools.inspector"); int inspectorHost = tools.LastOpenedHost;
        string initialPage = args.Contains("--page") ? Program.Argument(args, "--page") : "tools.components";
        int initialHost;
        if (initialPage == "tools.components") initialHost = componentHost;
        else if (initialPage == "tools.workspace") initialHost = workspaceHost;
        else { tools.Open(initialPage); initialHost = tools.LastOpenedHost; }
        surface = new GameObject("FerriteLib.Tools.IsolatedUi");
        behaviour = surface.AddComponent<PreviewBehaviour>();
        frameExporter = new NativeFrameExporter(app, behaviour.StartCoroutine, behaviour.StopCoroutine, () => behaviour.ActiveHost, game, inputPath, uiBaker);
        tools.FrameExporter = frameExporter;
        virtualStage = new VirtualStage(app, runtime, uiBaker, tools, frameExporter, backend);
        tools.Stage = virtualStage; behaviour.Stage = virtualStage;
        frameExporter.StageSource = () => virtualStage.Enabled ? new { stage = virtualStage.Read(), authorAndGeometry = tools.ReadFrameFacts(behaviour.ActiveHost?.Session.Identity) } : null;
        if (args.Contains("--stage"))
            virtualStage.Configure(JsonSerializer.SerializeToElement(new {
                width = args.Contains("--target-width") ? int.Parse(Program.Argument(args, "--target-width")) : 1920,
                height = args.Contains("--target-height") ? int.Parse(Program.Argument(args, "--target-height")) : 1080,
                uiScale = args.Contains("--ui-scale") ? float.Parse(Program.Argument(args, "--ui-scale"), System.Globalization.CultureInfo.InvariantCulture) : 1f }));
        string framePath = args.Contains("--export-frame") ? Program.Argument(args, "--export-frame") : Path.Combine(state, "frame-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".png");
        behaviour.Initialize(tools, app, initialHost, inspectorHost, frameExporter, framePath);
        tools.ViewportReader = () => new { windowWidth = EngineWindow.WindowWidth, windowHeight = EngineWindow.WindowHeight,
            visible = WindowVisible(app), focused = app.Window.IsFocused, language = tools.Language,
            layout = behaviour.ReadViewport() };
        tools.ViewportResizer = (width, height) =>
        {
#if WAYLITH_WINDOWING
            app.Window.RequestSize(Waylith.Windowing.WindowSize.Logical(width, height));
#else
            app.Window.Size = new int2(width, height);
#endif
            return new { requestedWidth = width, requestedHeight = height, state = "await-window-size-event-and-original-owner-draw" };
        };
        Type featureType = ui.GetType("RimWorldWaylith.Imgui.ImGuiRenderFeature", true)!;
        MethodInfo bind = typeof(LocalUiBridge).GetMethod(nameof(BindBuild), BindingFlags.NonPublic | BindingFlags.Static)!.MakeGenericMethod(host.GetType());
        object callback = bind.Invoke(null, new object[] { (Action)(() => draw.Invoke(dispatch, new[] { host })) })!;
        var feature = (IRenderFeature)Activator.CreateInstance(featureType, host, callback)!;
        app.FrameRenderer.AddFeature(feature); // FrameRenderer alone owns feature→host disposal.
        featureOwnsHost = true;
        app.FrameRenderer.AddFeature(frameExporter);
        previousEndOfFrameDrive = UnityStubs.EndOfFrame.DrivenByHost;
        UnityStubs.EndOfFrame.DrivenByHost = true;
        endOfFrameDriveChanged = true;
        app.FrameEnqueued += EndFrame;
        exitAfterExport = args.Contains("--exit-after-export");
        if (args.Contains("--export-frame")) frameExporter.Request(framePath);
        else if (exitAfterExport) throw new ArgumentException("--exit-after-export requires --export-frame.");
        if (args.Contains("--agent"))
        {
            rpc = new JsonRpcStream(Console.In, output, (method, p) => tools.DispatchClient("stdio", method, p));
            rpc.Start();
        }
        if (args.Contains("--attach")) pipe = new LocalPipeTransport(tools, state);
        app.PrePollEvents += BeforePoll;
        app.OnUpdate += Update;
#if WAYLITH_WINDOWING
        app.MainThreadWorkDone += CompleteInputFrame;
#endif
        app.BeforeGraphicsShutdown += Shutdown;
        LocalNativeBuild.RequireLoadedIdentity();
        Stage("uikit-pages-and-real-render-feature");
    }
    private static Action<T> BindBuild<T>(Action build) => _ => build();
    private static void InitializeUiLanguage(string game, string languageTag)
    {
        // Public, file-free UI preference defaults. Never Prefs.Init/Apply/Save.
        if (languageTag == "en")
        {
            var english = new Verse.LoadedLanguage("English")
            { info = new Verse.LanguageInfo { friendlyNameNative = "English", friendlyNameEnglish = "English", canBeTiny = true } };
            Verse.LanguageDatabase.activeLanguage = Verse.LanguageDatabase.defaultLanguage = english;
            GuiBackend.Current.SetTextLanguage("English");
            Stage("english-ui-metadata-and-file-free-preferences");
            return;
        }
        string languagePack = Path.Combine(game, "Data", "Core", "Languages", "ChineseSimplified (简体中文).tar");
        using var stream = File.OpenRead(languagePack);
        using var tar = new TarReader(stream);
        XElement? metadata = null;
        while (tar.GetNextEntry() is TarEntry entry)
            if (entry.Name.EndsWith("LanguageInfo.xml", StringComparison.Ordinal) && entry.DataStream != null)
            { metadata = XElement.Load(entry.DataStream); break; }
        if (metadata == null) throw new NotSupportedException("The selected game's Chinese UI language metadata is unavailable.");
        var language = new Verse.LoadedLanguage("ChineseSimplified")
        {
            info = new Verse.LanguageInfo
            {
                friendlyNameNative = (string?)metadata.Element("friendlyNameNative"),
                friendlyNameEnglish = (string?)metadata.Element("friendlyNameEnglish"),
                canBeTiny = (bool?)metadata.Element("canBeTiny") ?? true
            }
        };
        Verse.LanguageDatabase.activeLanguage = Verse.LanguageDatabase.defaultLanguage = language;
        GuiBackend.Current.SetTextLanguage("ChineseSimplified");
        Stage("real-chinese-ui-metadata-and-file-free-preferences");
    }
    private void BeforePoll(EngineApplication _)
    {
#if WAYLITH_WINDOWING
        // Waylith can deliver platform events before this callback. IME maintenance
        // remains here; the consumed input edges are retired after main-thread work.
        imeBegin.Invoke(null, new object[] { app.Window });
#else
        InputSystem.BeginFrame();
        imeBegin.Invoke(ime, null);
#endif
    }
    private void Update()
    {
        UnityStubs.FrameStart.Run();
        runtime.ConfigureScreen((int)EngineWindow.Width, (int)EngineWindow.Height);
        runtime.ConfigureScreenWindow(EngineWindow.WindowWidth, EngineWindow.WindowHeight);
        runtime.BeginFrame(Waylith.Time.DeltaTime, Waylith.Time.Elapsed);
        rpc?.Pump(wait: false);
        pipe?.Pump();
        tools!.Tick();
#if WAYLITH_WINDOWING
        nativeInput!.Dispatch(() => input.Invoke(dispatch, new[] { host }));
#else
        input.Invoke(dispatch, new[] { host });
#endif
        runtime.Update(Waylith.Time.DeltaTime, Waylith.Time.Elapsed); // Only this isolated Tool MonoBehaviour exists.
        frameExporter?.Tick();
        virtualStage?.Tick();
        if (exitAfterExport && frameExporter?.IsTerminal == true) app.Quit(frameExporter.Succeeded ? 0 : 1);
        if (tools!.ExitRequested || rpc?.IsClosed == true) app.Quit(0);
    }
#if WAYLITH_WINDOWING
    private void CompleteInputFrame(EngineApplication _) => nativeInput?.Complete();
#endif
    private void Shutdown(EngineApplication _) => Dispose();
    private void EndFrame(EngineApplication _) => frameExporter?.RunEndOfFrame();
    internal static void Stage(string stage) => Console.Error.WriteLine("[local17] " + stage);
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        var errors = new List<Exception>();
        void Attempt(string step, Action action)
        {
            try { action(); }
            catch (Exception error)
            {
                var cause = new InvalidOperationException(step, error);
                errors.Add(cause);
            }
        }
#if WAYLITH_WINDOWING
        app.MainThreadWorkDone -= CompleteInputFrame;
        Attempt("dispose-native-input-frame", () => nativeInput?.Dispose());
#endif
        app.PrePollEvents -= BeforePoll; app.OnUpdate -= Update; app.BeforeGraphicsShutdown -= Shutdown;
        app.FrameEnqueued -= EndFrame;
        if (endOfFrameDriveChanged) UnityStubs.EndOfFrame.DrivenByHost = previousEndOfFrameDrive;
        Attempt("dispose-stdio", () => rpc?.Dispose());
        Attempt("dispose-pipe", () => pipe?.Dispose());
        // The author shell releases its Host/capture before the borrowed execution is disposed.
        Attempt("dispose-tools-preview-owners", () => tools?.Dispose());
        Attempt("dispose-native-preview-executions", () => behaviour?.Dispose());
        Attempt("dispose-virtual-stage", () => virtualStage?.Dispose());
        if (surface != null) Attempt("destroy-preview-surface", () => UnityEngine.Object.DestroyImmediate(surface));
#if !WAYLITH_WINDOWING
        if (inputBridge != null)
        {
            foreach (string name in new[] { "OnCursorPos", "OnMouseButton", "OnScroll", "OnKey", "OnChar", "OnFocus" })
                Attempt("detach-input " + name, () => {
                EventInfo evt = app.Window.GetType().GetEvent(name)!;
                MethodInfo handler = inputBridge.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!;
                evt.RemoveEventHandler(app.Window, Delegate.CreateDelegate(evt.EventHandlerType!, inputBridge, handler));
                });
            UnityStubs.Internal.KeyboardLayout.LabelProvider = null;
        }
#endif
        if (dispatch != null && Keyboard.current != null)
        {
            Attempt("detach-text-input", () => {
                MethodInfo handler = dispatch.GetType().GetMethod("OnTextInput", BindingFlags.NonPublic | BindingFlags.Instance)!;
                Keyboard.current.onTextInput -= (Action<char>)Delegate.CreateDelegate(typeof(Action<char>), dispatch, handler);
            });
        }
        Attempt("dispose-ime", () => (ime as IDisposable)?.Dispose());
        GuiBackend.Current = null;
        TextMeshProBackend.Current = null;
        Verse.LanguageDatabase.activeLanguage = Verse.LanguageDatabase.defaultLanguage = null;
        if (!featureOwnsHost) Attempt("dispose-partial-init-imgui-host", () => (host as IDisposable)?.Dispose());
        Attempt("dispose-ui-baker", () => uiBaker?.Dispose());
        if (assetsMounted) Attempt("unmount-assets", () => ContentPack.Use(null, null, new Dictionary<string, string>()));
        try
        {
            Stage((errors.Count == 0 ? "closed-ui-input-backends-assets" : "ui-cleanup-incomplete")
                + "; host-owner=" + (featureOwnsHost ? "engine-feature" : "bridge-partial-init"));
        }
        catch (Exception error) { errors.Add(new InvalidOperationException("write-cleanup-diagnostic", error)); }
        if (errors.Count > 0) throw new AggregateException("Local UI bridge cleanup incomplete; independent exits attempted once.", errors);
    }
}

