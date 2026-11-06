using System.Reflection;
using FerriteLib.UiKit.Kernel;

namespace FerriteLib.UiKit.Tools;

public static class ToolsCompatibility
{
#if FER_LEGACY08
    public const string Profile = "Legacy08";
    public static Version Minimum => new(0, 8, 0);
    public static Version Maximum => new(0, 9, 0);
#else
    public const string Profile = "Current09";
    public static Version Minimum => new(0, 9, 0);
    public static Version Maximum => new(0, 10, 0);
#endif
    public const string Capability = "uikit.offline-workbench.v1";
    public static void RequireAssembly(Assembly assembly)
    {
        AssemblyName name = assembly.GetName();
        if (name.Name != "FerriteLib.UiKit" || name.Version < Minimum || name.Version >= Maximum)
            throw new NotSupportedException($"{Profile} requires FerriteLib [{Minimum},{Maximum}); select one matching fixed carrier.");
        if (assembly.GetType("FerriteLib.UiKit.Kernel.UiDocumentService")?.GetProperty("StatusRevision") == null)
            throw new NotSupportedException("This fixed Tools build requires the source-status repair extension. Select its paired fixed FL input/MVID; version range alone is insufficient.");
#if FER_LEGACY08
        object? token = assembly.GetType("FerriteLib.UiKit.Kernel.UiOfflineWorkbench")?
            .GetField("Capability", BindingFlags.Public | BindingFlags.Static)?.GetRawConstantValue();
        if (!Equals(token, Capability))
            throw new NotSupportedException("Legacy08 requires the explicit uikit.offline-workbench.v1 maintenance capability; API 0.8 alone is insufficient.");
#endif
    }
    internal static void RequireCarrier()
    {
        RequireAssembly(typeof(UiHost).Assembly);
        if (!FerriteLibVersion.Require(Minimum, Maximum, ToolsPage.Source, out string diagnostic))
            throw new NotSupportedException(diagnostic);
    }
}
