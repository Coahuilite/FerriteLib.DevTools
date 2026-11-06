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

namespace FerriteLib.UiKit.Tools.Native17;

// Fixed-build UI assembly only. No game Bootstrap, world/map, Config or save initialization.
internal sealed class LocalUiBridge : IDisposable
{
    private readonly EngineApplication app;
    private UnityRuntime runtime = null!;
    private object host = null!;
    private object dispatch = null!;
    private object? inputBridge;
    private MethodInfo draw = null!;
    private MethodInfo input = null!;
    private object? ime;
    private MethodInfo imeBegin = null!;
    private ToolsApplication? tools;
    private GameObject? surface;
    private PreviewBehaviour? behaviour;
    private JsonRpcStream? rpc;
    private LocalPipeTransport? pipe;
    private bool featureOwnsHost;
    private bool assetsMounted;
    private NativeFrameExporter? frameExporter;
    private bool exitAfterExport;
    private bool previousEndOfFrameDrive;
    private bool disposed;

    internal static int Run(string[] args, string game, string input, string state, TextWriter output)
    {
        Stage("constructing-independent-engine");
        Waylith.Logging.FileLog.SetDirectory(state);
        int width = ReadExtent(args, "--width", 1120, 320);
        int height = ReadExtent(args, "--height", 760, 240);
        int result;
        using (var app = new EngineApplication(new EngineApplicationOptions
        {
            Title = "FerriteLib UiKit Tools · local 1.7 preview", InitialWindowSize = new int2(width, height),
            HideWindow = args.Contains("--background"),
            ShowCrashDialog = false, EnableVideoDecode = false, AudioBackend = null
        }))
        using (var bridge = new LocalUiBridge(app))
        {
            bridge.Initialize(args, game, input, state, output);
            result = app.RunLoop();
        }
        Stage("independent-engine-exited-and-dispose-returned");
        return result;
    }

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
        host = Activator.CreateInstance(ui.GetType("RimWorldWaylith.Imgui.ImGuiHost", true)!, app, app.RenderContext!.FramesInFlight + 2)!;
        Stage("real-imgui-host");
        Type backendType = ui.GetType("RimWorldWaylith.Imgui.ImGuiGuiBackend", true)!;
        object backend = Activator.CreateInstance(backendType, host, null)!;
        GuiBackend.Current = (IGuiBackend)backend;
        InitializeUiLanguage(game, ToolsApplication.StartupLanguage(args));
        TextMeshProBackend.Current = (ITextMeshProBackend)host.GetType().GetProperty("TmpFontBackend")!.GetValue(host)!;
        Type dispatchType = ui.GetType("RimWorldWaylith.Imgui.ImguiDispatch", true)!;
        dispatch = Activator.CreateInstance(dispatchType, backend)!;
        draw = dispatchType.GetMethod("Draw")!;
        input = dispatchType.GetMethod("DispatchInput")!;
        // Existing bridge owns GLFW→Unity events. It is local to this disposable app/window.
        inputBridge = Activator.CreateInstance(ui.GetType("RimWorldWaylith.GlfwInputBridge", true)!, app)!;
        Type imeType = ui.GetType("RimWorldWaylith.WindowsImeBridge", true)!;
        ime = Activator.CreateInstance(imeType, app.Window)!;
        imeType.GetField("Current", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, ime);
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
        frameExporter = new NativeFrameExporter(app, behaviour.StartCoroutine, behaviour.StopCoroutine, () => behaviour.ActiveHost, game, inputPath);
        tools.FrameExporter = frameExporter;
        string framePath = args.Contains("--export-frame") ? Program.Argument(args, "--export-frame") : Path.Combine(state, "frame-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".png");
        behaviour.Initialize(tools, app, initialHost, inspectorHost, frameExporter, framePath);
        tools.ViewportReader = () => new { windowWidth = app.Window.Width, windowHeight = app.Window.Height,
            visible = app.Window.Visible, focused = app.Window.IsFocused, language = tools.Language,
            layout = behaviour.ReadViewport() };
        tools.ViewportResizer = (width, height) =>
        {
            app.Window.Size = new int2(width, height); // GLFW size only; never Focus/Show.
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
        app.BeforeGraphicsShutdown += Shutdown;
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
        InputSystem.BeginFrame();
        imeBegin.Invoke(ime, null);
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
        input.Invoke(dispatch, new[] { host });
        runtime.Update(Waylith.Time.DeltaTime, Waylith.Time.Elapsed); // Only this isolated Tool MonoBehaviour exists.
        frameExporter?.Tick();
        if (exitAfterExport && frameExporter?.IsTerminal == true) app.Quit(frameExporter.Succeeded ? 0 : 1);
        if (tools!.ExitRequested || rpc?.IsClosed == true) app.Quit(0);
    }
    private void Shutdown(EngineApplication _) => Dispose();
    private void EndFrame(EngineApplication _) => frameExporter?.RunEndOfFrame();
    internal static void Stage(string stage) => Console.Error.WriteLine("[local17] " + stage);
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        app.PrePollEvents -= BeforePoll; app.OnUpdate -= Update; app.BeforeGraphicsShutdown -= Shutdown;
        app.FrameEnqueued -= EndFrame;
        UnityStubs.EndOfFrame.DrivenByHost = previousEndOfFrameDrive;
        rpc?.Dispose();
        pipe?.Dispose();
        behaviour?.Dispose(); tools?.Dispose();
        if (surface != null) UnityEngine.Object.DestroyImmediate(surface);
        if (inputBridge != null)
        {
            foreach (string name in new[] { "OnCursorPos", "OnMouseButton", "OnScroll", "OnKey", "OnChar", "OnFocus" })
            {
                EventInfo evt = app.Window.GetType().GetEvent(name)!;
                MethodInfo handler = inputBridge.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!;
                evt.RemoveEventHandler(app.Window, Delegate.CreateDelegate(evt.EventHandlerType!, inputBridge, handler));
            }
            UnityStubs.Internal.KeyboardLayout.LabelProvider = null;
        }
        if (dispatch != null && Keyboard.current != null)
        {
            MethodInfo handler = dispatch.GetType().GetMethod("OnTextInput", BindingFlags.NonPublic | BindingFlags.Instance)!;
            Keyboard.current.onTextInput -= (Action<char>)Delegate.CreateDelegate(typeof(Action<char>), dispatch, handler);
        }
        (ime as IDisposable)?.Dispose();
        GuiBackend.Current = null;
        TextMeshProBackend.Current = null;
        Verse.LanguageDatabase.activeLanguage = Verse.LanguageDatabase.defaultLanguage = null;
        if (!featureOwnsHost) (host as IDisposable)?.Dispose();
        if (assetsMounted) ContentPack.Use(null, null, new Dictionary<string, string>());
        Stage("closed-ui-input-backends-assets; host-owner=" + (featureOwnsHost ? "engine-feature" : "bridge-partial-init"));
    }
}

