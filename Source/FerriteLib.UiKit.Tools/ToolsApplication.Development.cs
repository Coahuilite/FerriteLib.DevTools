using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using FerriteLib.UiKit.Kernel;
using FerriteLib.UiKit.Tools.Transport;

namespace FerriteLib.UiKit.Tools;

public sealed partial class ToolsApplication
{
    private readonly Dictionary<string, UiPreviewRegistration> registrations = new(StringComparer.Ordinal);
    private readonly List<object> providerInputs = new();
    private readonly List<IDisposable> providerResources = new();
    private readonly Dictionary<string, Func<UiLayoutPoint, UiLayoutPoint>> initialSizes = new(StringComparer.Ordinal);
    private readonly Dictionary<int, (Func<UiLayoutPoint, UiLayoutPoint> Size, string Source)> windowSizes = new();

    partial void InitializeDevelopment(string[] args)
    {
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] != "--registration") continue;
            if (++i == args.Length) throw new ArgumentException("--registration requires <author.dll>::<qualified-type>.");
            string[] address = args[i].Split("::", 2, StringSplitOptions.None);
            if (address.Length != 2) throw new ArgumentException("Use an explicit provider: <author.dll>::<qualified-type>.");
            string path = Path.GetFullPath(address[0]);
            AssemblyLoadContext.Default.Resolving += (_, name) =>
            {
                string adjacent = Path.Combine(Path.GetDirectoryName(path)!, name.Name + ".dll");
                return File.Exists(adjacent) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(adjacent) : null;
            };
            Type type = AssemblyLoadContext.Default.LoadFromAssemblyPath(path).GetType(address[1], throwOnError: true)!;
            MethodInfo? initialSize = null;
#if FER_WINDOW_SHELL
            MethodInfo? sizeCandidate = type.GetMethod("InitialSize", BindingFlags.Public | BindingFlags.Static, new[] { typeof(UiLayoutPoint) });
            if (sizeCandidate?.ReturnType == typeof(UiLayoutPoint)) initialSize = sizeCandidate;
#endif
            providerInputs.Add(new { path, type = type.FullName, assembly = type.Assembly.FullName,
                module = type.Assembly.ManifestModule.ModuleVersionId,
                initialSize = initialSize == null ? null : type.FullName + ".InitialSize(UiLayoutPoint)" });
            string measurement = native ? "Tools local 1.7: real Verse metrics / game ImGui backend" : "Tools headless: zero native text extent; structural control constraints only";
            object? returned;
            MethodInfo? contextual = type.GetMethod("Register", BindingFlags.Public | BindingFlags.Static, new[] { typeof(UiPreviewContext) });
            if (contextual != null)
                returned = contextual.Invoke(null, new object[] { new UiPreviewContext(metrics, translation, measurement, authorDirectory, watch, Language) });
            else if (typeof(IToolsPreviewProvider).IsAssignableFrom(type))
            {
                var provider = (IToolsPreviewProvider)Activator.CreateInstance(type)!;
                if (provider is IDisposable disposable) providerResources.Add(disposable);
                returned = provider.Register(metrics, translation, measurement);
            }
            else
            {
                MethodInfo method = type.GetMethod("Register", BindingFlags.Public | BindingFlags.Static,
                    new[] { typeof(ITextMetrics), typeof(IUiTranslation), typeof(string) })
                    ?? throw new ArgumentException("Provider must expose public static Register(ITextMetrics,IUiTranslation,string).");
                returned = method.Invoke(null, new object[] { metrics, translation, measurement });
            }
            IEnumerable<UiPreviewRegistration> items = returned switch
            {
                UiPreviewRegistration one => new[] { one },
                IEnumerable<UiPreviewRegistration> many => many,
                _ => throw new ArgumentException("Provider Register must return UiPreviewRegistration or IEnumerable<UiPreviewRegistration>.")
            };
            foreach (UiPreviewRegistration registration in items)
            {
                if (registrations.Count >= 64 || registration.Id.StartsWith("tools.", StringComparison.Ordinal))
                    throw new ArgumentException("Author registration capacity or reserved Tools ID.");
                registrations.Add(registration.Id, registration);
                if (initialSize != null) initialSizes.Add(registration.Id, initialSize.CreateDelegate<Func<UiLayoutPoint, UiLayoutPoint>>());
            }
        }
    }

    partial void DisposeDevelopment()
    {
        IDisposable[] owned = providerResources.ToArray();
        providerResources.Clear();
        var errors = new List<Exception>();
        foreach (IDisposable resource in owned)
            try { resource.Dispose(); }
            catch (Exception error) { errors.Add(new InvalidOperationException("dispose-provider " + resource.GetType().FullName, error)); }
        if (errors.Count > 0) throw new AggregateException("Provider cleanup incomplete.", errors);
    }

    private partial IEnumerable<object> RegisteredPreviews() => registrations.Values.Select(r =>
        (object)new { id = r.Id, name = r.Name, kind = r.Kind, nativeWrapper = WrapperEvidence, source = "explicit author Register; original UiPreviewInstance" });

    private partial object OpenRegistration(string id)
    {
        if (!registrations.TryGetValue(id, out UiPreviewRegistration? registration))
            throw new RpcFault(-32602, "No author registration with id: " + id);
        UiPreviewInstance instance = registration.Create();
#if FER_WINDOW_SHELL
        if (instance.WindowShell != null && !initialSizes.ContainsKey(id))
        {
            instance.Dispose();
            throw new NotSupportedException("A formal window needs its author's public InitialSize(UiLayoutPoint) policy; Tools does not substitute desktop or generic window dimensions.");
        }
#endif
        previews.Add(instance.Host.Session.Identity, (instance.Host, instance));
        if (initialSizes.TryGetValue(id, out var size))
            windowSizes.Add(instance.Host.Session.Identity, (size, id + ": InitialSize(UiLayoutPoint)"));
        LastOpenedHost = instance.Host.Session.Identity;
        workspace.RegisterTargetName(instance.Host.Session.Identity, registration.Name);
        return new { host = instance.Host.Session.Identity, source = instance.Host.Source, instance.SampleSource,
            instance.MeasurementSource, kind = registration.Kind, status = "opened", nativeWrapper = WrapperEvidence,
            preview = ReadPreviewCapability(instance.Host.Session.Identity) };
    }

    private partial object? DispatchDevelopment(string method, JsonElement p)
    {
        switch (method)
        {
            case "targets/connect":
                string requested = OptionalString(p, "access") ?? "ReadOnly";
                if (!Enum.TryParse(requested, out UiToolAccess access) || !Enum.IsDefined(access))
                    throw new RpcFault(-32602, "access must be ReadOnly or Operate.");
                if (access == UiToolAccess.Operate) RequireWrite();
                workspace.Connect(Int(p, "host"), access);
                return new { workspace.SelectedHost, workspace.Access, state = "connected" };
            case "targets/capture": return workspace.Capture(Budget(p), OptionalString(p, "node"));
            case "targets/disconnect": workspace.Disconnect(); return new { state = "closed", workspace.SelectedHost };
            case "requests/queue":
                RequireWrite();
                float? number = p.ValueKind == JsonValueKind.Object && p.TryGetProperty("number", out var n) ? n.GetSingle() : null;
                return workspace.Queue(String(p, "requestId"), String(p, "target"), new UiToolValue(number, OptionalString(p, "text")));
            case "requests/result": return workspace.Result(String(p, "requestId"));
            case "instruments/read": return workspace.ReadDiagnostics();
            case "cost/read": return workspace.ReadCostSample();
            case "cost/request": RequireWrite(); return workspace.QueueCostSample(String(p, "requestId"), Int(p, "passes"));
            case "timing/read": return workspace.ReadOwnerStats();
            case "timing/request": RequireWrite(); return workspace.QueueOwnerStats(String(p, "requestId"), Int(p, "calls"));
            case "timing/stop": RequireWrite(); return workspace.QueueOwnerStats(String(p, "requestId"), null);
            case "instruments/outline": RequireWrite(); workspace.SetOutline(p.GetProperty("enabled").GetBoolean()); return workspace.SamplingState;
            case "samples/start": RequireWrite(); workspace.BeginSample(OptionalInt(p, "passes", 32)); return workspace.SamplingState;
            case "samples/stop": RequireWrite(); workspace.StopSample(); return workspace.SamplingState;
            case "samples/state": return new { state = workspace.SamplingState, reports = workspace.SampleReports };
            case "previews/model":
                if (!previews.TryGetValue(Int(p, "host"), out var preview)) throw new RpcFault(-32011, "Unknown owned preview.");
                return new { model = preview.Page is ComponentPage component ? component.ModelSummary : "Use author-projected facts in targets/capture." };
            default: throw new RpcFault(-32601, "Method not available: " + method);
        }
    }
}

