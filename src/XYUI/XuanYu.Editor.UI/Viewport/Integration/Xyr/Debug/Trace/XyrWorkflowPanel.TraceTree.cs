using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private static XyrWorkflowTraceEntry? SelectedTrace(TreeView tree) =>
        (tree.SelectedItem as TreeViewItem)?.Tag as XyrWorkflowTraceEntry;

    private static TreeViewItem? PopulateTraceTree(TreeView tree, IReadOnlyList<XyrWorkflowTraceEntry> entries, int selected,
        IReadOnlyCollection<Guid>? breakpoints = null)
    {
        tree.Items.Clear();
        var parents = new Stack<TreeViewItem>();
        TreeViewItem? target = null;
        foreach (var entry in entries)
        {
            while (parents.Count > entry.Depth) parents.Pop();
            var item = new TreeViewItem { Header = TraceHeader(entry, breakpoints), Tag = entry, IsExpanded = true };
            if (parents.TryPeek(out var parent)) parent.Items.Add(item); else tree.Items.Add(item);
            parents.Push(item);
            if (entry.Sequence == selected) target = item;
        }
        StyleTraceTree(tree.Items.OfType<TreeViewItem>().ToArray(), []);
        if (target is not null) tree.SelectedItem = target;
        return target;
    }

    private static Control TraceHeader(XyrWorkflowTraceEntry entry, IReadOnlyCollection<Guid>? breakpoints, bool showCurrent = true)
    {
        var label = $"{entry.Sequence:D2} {entry.DisplayName} · {TraceStatus(entry)}";
        if (entry.Branches.Count > 0) label += " · " + string.Join(" / ", entry.Branches);
        if (breakpoints is null) return Text(label);
        bool current = showCurrent && entry.Status == XyrWorkflowTraceStatus.Waiting;
        bool marked = breakpoints.Contains(entry.StepId);
        var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs };
        header.Children.Add(EditorBreakpointMarker.Glyph(marked, current, false));
        header.Children.Add(Text(label));
        return header;
    }

    private static void StyleTraceTree(TreeViewItem[] items, bool[] continuations)
    {
        for (int i = 0; i < items.Length; i++)
        {
            bool last = i == items.Length - 1;
            EditorNativeTreeLayout.Apply(items[i], continuations.Length, continuations, last);
            StyleTraceTree(items[i].Items.OfType<TreeViewItem>().ToArray(), [..continuations, !last]);
        }
    }

    private static string TraceStatus(XyrWorkflowTraceEntry entry) => entry.Status switch
    {
        XyrWorkflowTraceStatus.Waiting => "待执行",
        XyrWorkflowTraceStatus.Running => "运行中",
        XyrWorkflowTraceStatus.Completed => "完成",
        XyrWorkflowTraceStatus.Faulted => "异常",
        _ => "已停止"
    };
}