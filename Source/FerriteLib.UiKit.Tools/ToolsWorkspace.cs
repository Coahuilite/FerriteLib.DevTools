using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using FerriteLib.UiKit.Kernel;
using FerriteLib.UiKit.Kernel.Widgets;

namespace FerriteLib.UiKit.Tools;

/// <summary>Human Tools state. Host/session identity and target state remain in FerriteLib.</summary>
public sealed partial class ToolsWorkspace : IDisposable
{
    private readonly List<UiTreeRow> targets = new();
    private readonly List<UiTreeRow> nodes = new();
    private readonly BoundedResults<UiHostObservation> readings = new(16);
    private UiHostDiscovery? discovery;
    private UiHostObservation? reading;
    private string readingContext = "";
    private string selectedNode = "";
    private bool disposed;
    private readonly Dictionary<int, string> targetNames = new();
    public Func<int, string, string>? SourceExplanation { get; set; }
    public Action? ReloadAuthor { get; set; }
    public string SourceSummary { get; private set; } = "";
    public string SelectedNode => selectedNode;
    public UiToolSelection? ReadHighlight() => connection?.ReadSelection();
    public void RefreshSource()
    {
        UiObservedNode? node = reading?.Nodes.FirstOrDefault(n => n.Key == selectedNode);
        string element = node?.Facts.FirstOrDefault(f => f.Name == "identity")?.Value ?? "";
        SourceSummary = SelectedHost.HasValue ? SourceExplanation?.Invoke(SelectedHost.Value, element) ?? "" : "";
        Notify();
    }

    public int? SelectedHost { get; private set; }
    private readonly HashSet<int> selfHosts = new();
    private int selfHost;
    public int SelfHost { get => selfHost; set { selfHost = value; selfHosts.Add(value); } }
    public void UnregisterSelfHost(int identity) { selfHosts.Remove(identity); if (selfHost == identity) selfHost = 0; }
    public IReadOnlyList<UiTreeRow> Targets => targets;
    public IReadOnlyList<UiTreeRow> Nodes => nodes;
    public string Notice { get; private set; } = "";
    public bool TechnicalDetails { get; set; }
    public string Selection => SelectedHost.HasValue ? "Host / session " + SelectedHost : "No target selected";
    public bool HasTarget => SelectedHost.HasValue;
    public string TargetSource => discovery?.Hosts.FirstOrDefault(h => h.Host == SelectedHost)?.Source ?? "";
    public IReadOnlyList<UiChoice<int>> TargetChoices => new[] { new UiChoice<int>("先选目标", -1) }
        .Concat(discovery?.Hosts.Select(h => new UiChoice<int>(TargetName(h.Host, h.Source) + " · Host " + h.Host, h.Host)) ?? Enumerable.Empty<UiChoice<int>>()).ToArray();
    public void RegisterTargetName(int identity, string name) => targetNames[identity] = name;
    public string TargetName(int identity, string source) => targetNames.TryGetValue(identity, out string? name) ? name
        : source == ToolsPage.Source ? "工具工作区（只读）" : source == ToolsPage.Source + "/components" ? "组件预览"
        : source == ToolsPage.Source + "/shell" ? "独立窗口（只读）" : source[(source.LastIndexOf('/') + 1)..];
    public string ReadingSummary => reading == null ? "NotSampled — select Read target."
        : reading.Status + " · frame " + reading.Frame + " · definition " + reading.Definition
          + " · " + reading.Nodes.Count + " nodes" + (reading.Truncated ? " · truncated" : "")
          + (reading.Reason.Length > 0 ? "\n" + reading.Reason : "") + "\n" + readingContext;
    public string ResultSummary => readings.Count + " / " + readings.Capacity
        + " reads · " + readings.Evicted + " evicted; " + captures.Count + " / " + captures.Capacity
        + " captures · " + captures.Evicted + " evicted";
    public UiHostObservation? LastReading => reading;
    public UiHostObservation[] Readings => readings.Snapshot();
    public event Action? Changed;
    public event Action<int>? TargetSelected;
    public string HighlightSummary
    {
        get
        {
            UiToolSelection? selection = ReadHighlight();
            string Rect(UiLayoutRect? rect) => rect is UiLayoutRect r ? $"{r.X:0.##},{r.Y:0.##} · {r.Width:0.##} × {r.Height:0.##}" : "未采样";
            return selection == null ? "尚未选节点" : selection.Status + "\n实际窗口框：" + Rect(selection.Window)
                + "\n实际 clip：" + Rect(selection.Clip) + "\n空间：logical Host-window（原 draw walk）";
        }
    }
    public string LayoutDetails
    {
        get
        {
            if (ReferenceEquals(layoutReading, reading) && layoutNode == selectedNode) return cachedLayoutDetails;
            layoutReading = reading; layoutNode = selectedNode;
            UiObservedNode? node = reading?.Nodes.FirstOrDefault(n => n.Key == selectedNode);
            if (node == null) return cachedLayoutDetails = "读取树后选节点。删除／未布局的节点没有当前布局框。";
            string Value(string name) => node.Facts.FirstOrDefault(f => f.Name == name)?.Value ?? "";
            string Rect(string name)
            {
                string[] parts = Value(name).Split(',');
                return parts.Length == 4 ? parts[2] + " × " + parts[3] + " @ " + parts[0] + ", " + parts[1] : Value(name);
            }
            string id = Value("author-element");
            if (id.Length == 0) id = Value("identity");
            var text = new StringBuilder(id.Length > 0 ? id : node.Kind).Append(" · ").Append(node.Kind);
            if (Value("author-template").Length > 0) text.Append("\n模板：").Append(Value("author-template"));
            UiObservedFact? geometry = node.Facts.FirstOrDefault(f => f.Name == "geometry");
            text.Append("\n\n排列 · ").Append(geometry?.Status.ToString() ?? reading!.Status.ToString())
                .Append(" · pass ").Append(Value("layout-frame"));
            text.Append("\n尺寸：").Append(Rect("geometry"));
            if (geometry != null) text.Append("\n来源／空间：").Append(geometry.Source);
            if (Value("computed.measure-width").Length > 0) text.Append("\n测量宽度：").Append(Value("computed.measure-width"));
            if (Value("scroll-content").Length > 0) text.Append("\nScroll 内容：").Append(Rect("scroll-content"));
            if (Value("computed.scroll-position").Length > 0) text.Append("\nScroll 位置：").Append(Value("computed.scroll-position"));
            if (geometry?.Reason.Length > 0) text.Append('\n').Append(geometry.Reason);
            if (Value("parent.kind").Length > 0)
            {
                text.Append("\n\n父级 · ").Append(Value("parent.kind")).Append("\n尺寸：").Append(Rect("parent.geometry"))
                    .Append("\n宽度预算：").Append(Value("parent.measure-width"));
                if (Value("parent.height-reference") == "True") text.Append("\n当前 MatchContent 采用父级独立高度参照");
            }
            void Group(string title, string prefix)
            {
                var facts = node.Facts.Where(f => f.Name.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
                if (facts.Length == 0) return;
                text.Append("\n\n").Append(title);
                foreach (UiObservedFact fact in facts)
                    text.Append('\n').Append(fact.Name.Substring(prefix.Length)).Append(" = ").Append(fact.Value)
                        .Append(prefix == "resolved." && fact.Name is "resolved.gap" or "resolved.padding.LTRB"
                            ? fact.Source.StartsWith("manifest/") ? "（声明）" : "（主题）" : "");
            }
            Group("XML／有效声明", "declared.");
            Group("作者 prepare 输入", "input.");
            Group("当前解析生效值", "resolved.");
            return cachedLayoutDetails = text.ToString();
        }
    }
    private UiHostObservation? layoutReading, detailsReading;
    private string layoutNode = "", detailsNode = "", cachedLayoutDetails = "读取树后选节点。", cachedNodeDetails = "读取目标后选节点。";
    private bool detailsTechnical;

    public UiHostDiscovery RefreshTargets()
    {
        RequireActive();
        discovery = UiHost.ObserveLiveHosts(128);
        RebuildTargets();
        Notice = discovery.Truncated ? "列表已截断，未列出不表示不存在。" : "";
        Notify();
        return discovery;
    }

    private void RebuildTargets()
    {
        targets.Clear();
        if (discovery == null) return;
        foreach (UiHostObservation item in discovery.Hosts)
            targets.Add(new UiTreeRow(item.Host.ToString(CultureInfo.InvariantCulture), 0,
                TargetName(item.Host, item.Source) + " · Host " + item.Host,
                selected: SelectedHost == item.Host));
    }

    public void SelectHost(int host)
    {
        RequireActive();
        StopTargetWork();
        SelectedHost = host;
        selectedNode = "";
        SourceSummary = "";
        reading = null;
        costSample = null; costHost = null; costRequest = null;
        ownerStats = null; ownerStatsHost = null;
        // Keep provenance with the selected identity, including after a Tools-owned preview closes.
        ownerStatsTarget = IsOwnedPreview?.Invoke(host) == true ? "tools-owned-preview" : "external-live-host";
        ownerStatsRequest = null; OwnerStatsSummary = "Host计时未读取 · 调用/event统计，不是FPS";
#if FER_OWNER_SAMPLING
        retiredStatsConnection = null;
#endif
        nodes.Clear();
        RebuildTargets();
        Notice = "";
        Notify();
        TargetSelected?.Invoke(host);
    }

    public UiHostObservation Read(string? subtree = null)
    {
        RequireActive();
        if (!SelectedHost.HasValue) throw new InvalidOperationException("Select a target first.");
        var budget = new UiObservationBudget(128, 16, 1024, 64);
        reading = UiHost.ObserveLiveHost(SelectedHost.Value, budget, subtree);
        ShowReading(reading, subtree, budget);
        return reading;
    }

    internal static string ReadingFeedback(UiHostObservation current, string? subtree, UiObservationBudget budget)
    {
        string context = $"Host {current.Host} · node {(string.IsNullOrEmpty(subtree) ? "(root)" : subtree)} · budget {budget.Nodes}/{budget.Depth}/{budget.Text}/{budget.Items}";
        string next = current.Status switch
        {
            UiObservationStatus.NotFound when current.Reason == "no-live-host-with-identity" => "该身份没有活 Host；保留身份，不自动改投。",
            UiObservationStatus.NotFound => "本次查询未找到；核对完整 key／scope 和原 reason，不能据此判断隐藏、移除或 Host 关闭。",
            UiObservationStatus.Stale or UiObservationStatus.NotSampled => "当前事实未就绪；核原 reason，读取不推进／prepare，不保证多等几帧恢复。",
            UiObservationStatus.Unsupported => "原 owner 不支持该观察；核构建能力及当前宿主／Host 条件。",
            UiObservationStatus.Failed => "原观察失败；保原 reason，不自动重试或更换目标。",
            _ => ""
        };
        if (current.Truncated) next += " 结果已截断；从刚返回的父节点完整 key 缩小子树再读，未列出不表示不存在。";
        return context + (next.Length == 0 ? "" : "\n" + next.Trim());
    }

    private void ShowReading(UiHostObservation current, string? subtree, UiObservationBudget budget)
    {
        reading = current;
        readings.Add(current);
        nodes.Clear();
        foreach (UiObservedNode node in reading.Nodes)
            nodes.Add(new UiTreeRow(node.Key, node.Depth, NodeCaption(node),
                selected: node.Key == selectedNode));
        readingContext = ReadingFeedback(current, subtree, budget);
        Notice = current.Status != UiObservationStatus.Sampled || current.Truncated
            ? current.Status + " · " + current.Reason + "\n" + readingContext : "";
        RefreshSource();
        Notify();
    }

    public void SelectNode(string key)
    {
        RequireActive();
        if (!SelectedHost.HasValue) throw new InvalidOperationException("Select and read a target first.");
        if (selfHosts.Contains(SelectedHost.Value)) throw new InvalidOperationException("Tools self-inspection does not highlight its own controls.");
        connection ??= UiHost.ConnectLiveTools(SelectedHost.Value, ToolsCompatibility.Minimum, ToolsCompatibility.Maximum);
        UiToolSelection? prior = connection.ReadSelection();
        if (prior?.Node != key || prior.Status == "removed-or-replaced") connection.SelectNode(key);
        selectedNode = key;
        if (reading != null)
        {
            nodes.Clear();
            foreach (UiObservedNode node in reading.Nodes)
                nodes.Add(new UiTreeRow(node.Key, node.Depth, NodeCaption(node), selected: node.Key == key));
        }
        RefreshSource();
    }
    private static string NodeCaption(UiObservedNode node)
    {
        string? id = node.Facts.FirstOrDefault(f => f.Name == "author-element")?.Value
            ?? node.Facts.FirstOrDefault(f => f.Name == "identity")?.Value;
        return (string.IsNullOrEmpty(id) ? node.Kind : id) + " · " + node.Kind;
    }

    public string NodeDetails
    {
        get
        {
            if (ReferenceEquals(detailsReading, reading) && detailsNode == selectedNode && detailsTechnical == TechnicalDetails) return cachedNodeDetails;
            detailsReading = reading; detailsNode = selectedNode; detailsTechnical = TechnicalDetails;
            if (reading == null) return cachedNodeDetails = "Read a target, then select a node.";
            foreach (UiObservedNode node in reading.Nodes)
            {
                if (node.Key != selectedNode) continue;
                var text = new StringBuilder(node.Path).Append('\n').Append(node.Kind).Append(" · key ").Append(node.Key)
                    .Append("\n父节点：").Append(node.Parent ?? "根");
                foreach (UiObservedFact fact in node.Facts)
                {
                    if (!TechnicalDetails && (fact.Name.StartsWith("colour.", StringComparison.Ordinal) || fact.Name.StartsWith("metric.", StringComparison.Ordinal)
                        || fact.Name.StartsWith("text-font.", StringComparison.Ordinal) || fact.Name.StartsWith("text-paint.", StringComparison.Ordinal)
                        || fact.Name is "font" or "font-size" or "role" or "hit" or "native-focus" or "pointer-can-receive")) continue;
                    text.Append('\n').Append(fact.Name).Append(": ").Append(fact.Value)
                        .Append(" [").Append(fact.Status).Append("; ").Append(fact.Source).Append(']')
                        .Append(fact.Truncated ? " (truncated)" : "")
                        .Append(fact.Reason.Length == 0 ? "" : " — " + fact.Reason);
                }
                return cachedNodeDetails = text.ToString();
            }
            return cachedNodeDetails = "Select a node to inspect its state, geometry and source.";
        }
    }

    private void RequireActive()
    {
        if (disposed) throw new ObjectDisposedException(nameof(ToolsWorkspace));
    }
    private void Notify() => Changed?.Invoke();
    public void Report(string message) { Notice = message; Notify(); }
    public void Execute(Action action)
    {
        try { action(); }
        catch (Exception error) when (error is InvalidOperationException or NotSupportedException or IOException or UnauthorizedAccessException or ArgumentException or FormatException or OverflowException)
        { Report(error.GetType().Name + ": " + error.Message); }
    }
    partial void StopTargetWork();
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        try { StopTargetWork(); }
        finally { Changed = null; TargetSelected = null; SourceExplanation = null; ReloadAuthor = null; IsOwnedPreview = null; }
    }
}
