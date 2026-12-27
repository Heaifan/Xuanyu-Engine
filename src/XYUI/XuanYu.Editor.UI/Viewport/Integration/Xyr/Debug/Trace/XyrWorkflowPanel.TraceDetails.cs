using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using XuanYu.Core.Xyl;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private static void RefreshTraceDetails(StackPanel host, XyrWorkflowTraceEntry entry, bool debugging = false)
    {
        host.Children.Clear();
        bool pending = entry.Status is XyrWorkflowTraceStatus.Waiting or XyrWorkflowTraceStatus.Running;
        string elapsed = pending ? "尚未完成" : $"{entry.Elapsed.TotalMilliseconds:F3} ms";
        string branch = entry.Branches.Count == 0 ? "" : " · 分支 " + string.Join(" → ", entry.Branches);
        var info = Hint($"{entry.DisplayName} / {entry.InstructionId} · Tick {entry.Tick} · 深度 {entry.Depth} · {TraceStatus(entry)}{branch} · 耗时（含子指令）：{elapsed}");
        info.Margin = new Thickness(EditorSpacing.Sm, EditorSpacing.Micro);
        if (debugging) ToolTip.SetTip(info, "调试耗时可能包含子指令暂停等待，不作为性能基准。");
        host.Children.Add(info);
        if (entry.Error is { } error)
        {
            var failure = Hint(error); failure.Foreground = EditorTheme.Error; failure.Margin = new Thickness(EditorSpacing.Sm, EditorSpacing.Micro);
            host.Children.Add(failure);
        }
        host.Children.Add(TraceValues(entry, pending));
    }

    private static Control TraceValues(XyrWorkflowTraceEntry entry, bool pending)
    {
        var body = new StackPanel { Margin = new Thickness(EditorSpacing.Xs, 0) };
        body.Children.Add(ValueRow("类型", "名称", "执行前", "执行后", false, true));
        AppendTraceValues(body, "变量", entry.VariablesBefore, pending ? null : entry.VariablesAfter);
        AppendTraceValues(body, "输出", entry.OutputsBefore, pending ? null : entry.OutputsAfter);
        return body;
    }

    private static void AppendTraceValues(StackPanel body, string type, IReadOnlyDictionary<string, XylValue> before,
        IReadOnlyDictionary<string, XylValue>? after)
    {
        var names = before.Keys.Union(after?.Keys ?? Enumerable.Empty<string>()).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        if (names.Length == 0) body.Children.Add(ValueRow(type, "—", "无", after is null ? "待完成" : "无", false, false));
        foreach (string name in names)
        {
            string oldValue = before.TryGetValue(name, out var old) ? TraceValue(old) : "—";
            string newValue = after is null ? "待完成" : after.TryGetValue(name, out var next) ? TraceValue(next) : "—";
            body.Children.Add(ValueRow(type, name, oldValue, newValue, after is not null && oldValue != newValue, false));
        }
    }

    private static Control ValueRow(string type, string name, string before, string after, bool changed, bool header)
    {
        var row = new Grid { ColumnDefinitions = new("56,1.2*,*,*"), ColumnSpacing = EditorSpacing.Sm, MinHeight = 22 };
        var cells = new[] { Text(type), Text(name), Text(before), Text(after) };
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i].TextWrapping = TextWrapping.Wrap;
            if (header) { cells[i].FontWeight = FontWeight.SemiBold; cells[i].Foreground = EditorTheme.TextSub; }
            Place(row, cells[i], i);
        }
        if (changed) { cells[3].Foreground = EditorTheme.Accent; cells[3].FontWeight = FontWeight.SemiBold; }
        return new Border { Child = row, Padding = new Thickness(EditorSpacing.Xs, 0), BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(0, 0, 0, 1), Background = header ? EditorTheme.PanelHeaderBg : EditorTheme.PanelBg };
    }
}