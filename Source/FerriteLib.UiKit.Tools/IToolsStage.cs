using System.Text.Json;

namespace FerriteLib.UiKit.Tools;

/// <summary>Optional native stage; the existing desktop viewport and backbuffer contracts stay separate.</summary>
public interface IToolsStage
{
    object Read();
    object Configure(JsonElement parameters);
    object View(JsonElement parameters);
    object Export(string path, string kind);
    object ExportState();
}

/// <summary>Optional coordinate inspection. Existing IToolsStage implementations acquire no new members.</summary>
public interface IToolsCoordinateStage
{
    object HitTest(JsonElement parameters);
    object SelectAt(JsonElement parameters);
}

/// <summary>The native toolbar's pending target draft; applying is separate from editing.</summary>
public interface IToolsStageEditor
{
    object ReadTargetEditor();
    object EditTarget(JsonElement parameters);
    object ApplyTarget();
}
