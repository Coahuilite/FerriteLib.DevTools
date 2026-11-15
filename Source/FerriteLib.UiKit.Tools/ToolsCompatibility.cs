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
#if FER_OWNER_SAMPLING
    public const int OwnerSamplingVersion = 1;
#else
    public const int OwnerSamplingVersion = 0;
#endif
#if FER_COORDINATE_HIT
    public const int CoordinateHitTest = 1;
#else
    public const int CoordinateHitTest = 0;
#endif
#if FER_WINDOW_SHELL
    public const int WindowShellContract = 1;
    public const int SelectionOutlinePresentation = 1;
#else
    public const int WindowShellContract = 0;
    public const int SelectionOutlinePresentation = 0;
#endif
    public static void RequireAssembly(Assembly assembly)
    {
        AssemblyName name = assembly.GetName();
        if (name.Name != "FerriteLib.UiKit" || name.Version < Minimum || name.Version >= Maximum)
            throw new NotSupportedException($"{Profile} requires FerriteLib [{Minimum},{Maximum}); select one matching fixed carrier.");
        if (assembly.GetType("FerriteLib.UiKit.Kernel.UiDocumentService")?.GetProperty("StatusRevision") == null)
            throw new NotSupportedException("This fixed Tools build requires the source-status repair extension. Select its paired fixed FL input/MVID; version range alone is insufficient.");
#if FER_OWNER_SAMPLING
        object? samplingVersion = assembly.GetType("FerriteLib.UiKit.Kernel.UiToolConnection")?.GetField("OwnerSamplingVersion")?.GetRawConstantValue();
        if (!Equals(samplingVersion, OwnerSamplingVersion))
            throw new NotSupportedException("This explicit owner-sampling build requires its paired FL09 OwnerSamplingVersion=1 carrier.");
#endif
#if FER_WINDOW_SHELL
        object? shellVersion = assembly.GetType("FerriteLib.UiKit.Kernel.UiWindowShell")?.GetField("ContractVersion")?.GetRawConstantValue();
        object? selectionVersion = assembly.GetType("FerriteLib.UiKit.Kernel.UiToolConnection")?.GetField("SelectionOutlinePresentationVersion")?.GetRawConstantValue();
        if (!Equals(shellVersion, WindowShellContract) || !Equals(selectionVersion, SelectionOutlinePresentation))
            throw new NotSupportedException("This explicit WindowShell build requires the paired FL09 window-shell/selection-presentation v1 carrier; old p2/p5 inputs retain their separate Tools build.");
#endif
#if FER_COORDINATE_HIT
        object? hitVersion = assembly.GetType("FerriteLib.UiKit.Kernel.UiToolConnection")?.GetField("CoordinateHitTestVersion")?.GetRawConstantValue();
        if (!Equals(hitVersion, CoordinateHitTest))
            throw new NotSupportedException("This explicit coordinate-hit build requires the paired FL09 CoordinateHitTestVersion=1 carrier; use the separate old Tools build for v1/p2/p5.");
#endif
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
