using System.Text.Json;
using FerriteLib.UiKit.Kernel;
using FerriteLib.UiKit.Tools.Transport;

namespace FerriteLib.UiKit.Tools;

public sealed partial class ToolsWorkspace
{
    public string ExportPath { get; set; } = Path.Combine(Environment.CurrentDirectory, "UiKitTools-export-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".json");
    public string Export(string path)
    {
        RequireActive();
        string fullPath = Path.GetFullPath(path);
        using (var file = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read))
            JsonSerializer.Serialize(file, new { product = "FerriteLib UiKit Tools", ferriteLib = typeof(UiHost).Assembly.FullName,
                module = typeof(UiHost).Assembly.ManifestModule.ModuleVersionId, selectedHost = SelectedHost,
                readings = Readings, captures = Captures, requests = Requests, sampling = SamplingState, sampleReports = SampleReports,
                originalWindowCost = CostSample, genericOwnerTiming = OwnerStats }, RpcJson.Options);
        Report("已导出 " + Path.GetFileName(fullPath));
        return fullPath;
    }
}
