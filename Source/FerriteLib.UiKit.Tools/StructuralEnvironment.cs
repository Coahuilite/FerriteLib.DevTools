using FerriteLib.UiKit.Kernel;

namespace FerriteLib.UiKit.Tools;

/// <summary>Explicit non-visual policy. It creates the real tree, not glyph or pixel evidence.</summary>
internal sealed class StructuralMetrics : ITextMetrics
{
    // Text has no native extent in a headless process. Padding/control constraints still arrange.
    public float MeasureText(string text, UiFont font, float width) => 0;
    public float MeasureWidth(string text, UiFont font) => 0;
}

public sealed class LiteralTranslation : IUiTranslation
{
    public string Translate(string key) => key;
    public int TranslationRevision => 0;
}

