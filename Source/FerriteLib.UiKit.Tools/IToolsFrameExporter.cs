namespace FerriteLib.UiKit.Tools;

/// <summary>Optional real-host frame export. It never supplies a substitute renderer.</summary>
public interface IToolsFrameExporter
{
    object Request(string path);
    object Read();
}
