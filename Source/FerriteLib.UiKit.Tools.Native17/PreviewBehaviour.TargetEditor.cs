using System.Globalization;
using System.Text.Json;
using FerriteLib.UiKit.Kernel;

namespace FerriteLib.UiKit.Tools.Native17;

public sealed partial class PreviewBehaviour
{
    private UiBindings? toolbarBindings;
    private string targetWidth = "1920", targetHeight = "1080", uiScale = "1";
    private bool targetPending;
    private string targetError = "";

    // The toolbar and protocol edit the same pending values; neither edits the live target.
    private void SetTargetText(string field, string value)
    {
        if (field == "target-width") targetWidth = value;
        else if (field == "target-height") targetHeight = value;
        else uiScale = value;
        targetPending = true;
        targetError = "";
        NotifyTargetEditor();
    }
    private void NotifyTargetEditor()
    {
        foreach (string field in new[] { "target-width", "target-height", "ui-scale", "stage-state", "stage-notice" })
            toolbarBindings?.NotifyChanged(field);
    }
    private void OnTargetConfigured()
    {
        if (!targetPending) SynchronizeTargetEditor();
        else NotifyTargetEditor(); // A remote adoption must not replace an in-progress human draft.
    }
    private void SynchronizeTargetEditor()
    {
        if (Stage != null)
        {
            var value = Stage.TargetConfiguration;
            targetWidth = value.Width.ToString(CultureInfo.InvariantCulture);
            targetHeight = value.Height.ToString(CultureInfo.InvariantCulture);
            uiScale = value.Requested.ToString(CultureInfo.InvariantCulture);
        }
        NotifyTargetEditor();
    }
    private string TargetEditorNotice => targetError.Length > 0 ? "未应用：" + targetError + "；原目标保留。"
        : targetPending ? $"待应用：{targetWidth} × {targetHeight}／UI {uiScale}；当前仍使用已采用目标。"
        : Stage?.TargetConfiguration.Reason.Length > 0 ? "游戏 UI 已按当前最小逻辑视口／DPI 规则钳制。"
        : tools.Workspace.Notice;

    public object ReadTargetEditor()
    {
        VirtualStage stage = Stage ?? throw new NotSupportedException("No native stage.");
        var applied = stage.TargetConfiguration;
        return new { pending = targetPending, draft = new { width = targetWidth, height = targetHeight, uiScale }, error = targetError,
            applied = new { enabled = stage.Enabled, width = applied.Width, height = applied.Height,
                requestedUiScale = applied.Requested, effectiveUiScale = applied.Effective, reason = applied.Reason, targetRevision = applied.Revision },
            shellHost = shell?.Session.Identity, notice = TargetEditorNotice };
    }
    public object EditTarget(JsonElement parameters)
    {
        if (parameters.ValueKind != JsonValueKind.Object) throw new ArgumentException("Target draft requires an object of optional width/height/uiScale strings.");
        string? Text(string key)
        {
            if (!parameters.TryGetProperty(key, out var value)) return null;
            return value.ValueKind == JsonValueKind.String ? value.GetString()! : throw new ArgumentException("Draft " + key + " must be a string.");
        }
        string? width = Text("width"), height = Text("height"), scale = Text("uiScale");
        if (width != null) SetTargetText("target-width", width);
        if (height != null) SetTargetText("target-height", height);
        if (scale != null) SetTargetText("ui-scale", scale);
        return ReadTargetEditor();
    }
    public object ApplyTarget()
    {
        try
        {
            if (!int.TryParse(targetWidth, NumberStyles.Integer, CultureInfo.InvariantCulture, out int width)
                || !int.TryParse(targetHeight, NumberStyles.Integer, CultureInfo.InvariantCulture, out int height)
                || !float.TryParse(uiScale, NumberStyles.Float, CultureInfo.InvariantCulture, out float scale)
                || !float.IsFinite(scale))
                throw new ArgumentException("像素尺寸须为整数，UI 比例须为有限数值");
            (Stage ?? throw new NotSupportedException("No native stage.")).Configure(JsonSerializer.SerializeToElement(new { width, height, uiScale = scale }));
            targetPending = false;
            targetError = "";
            SynchronizeTargetEditor();
            return ReadTargetEditor();
        }
        catch (Exception error)
        {
            targetError = error.Message;
            NotifyTargetEditor();
            throw;
        }
    }
}
