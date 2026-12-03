using FerriteLib.UiKit.Kernel;

namespace FerriteLib.DevTools;

/// <summary>Optional author-owned reload documents; no access to business settings or saves.</summary>
public interface IToolsDocumentPage
{
    UiDocumentService Documents { get; }
}
