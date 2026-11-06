using FerriteLib.UiKit.Kernel;

namespace FerriteLib.UiKit.Tools;

/// <summary>Explicit author plug-in. Implementations compose the real page with isolated sample data.</summary>
public interface IToolsPreviewProvider
{
    IReadOnlyList<UiPreviewRegistration> Register(ITextMetrics metrics, IUiTranslation translation, string measurementSource);
}
