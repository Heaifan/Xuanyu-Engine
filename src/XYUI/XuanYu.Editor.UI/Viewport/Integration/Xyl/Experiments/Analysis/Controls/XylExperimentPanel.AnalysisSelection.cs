using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private XylExperimentResult? _selectionResult;
    private readonly HashSet<Guid?> _hiddenObjects = [];
    private bool IsObjectShown(Guid? id) => !_hiddenObjects.Contains(id);

    private void AddObjectSelection(XylExperimentResult result, XylExperimentGroupStatistics[] groups, WrapPanel row)
    {
        if (!ReferenceEquals(result, _selectionResult))
        { _selectionResult = result; _hiddenObjects.Clear(); }
        var objects = groups.DistinctBy(g => g.ObjectId).ToArray();
        var list = new StackPanel { Spacing = EditorSpacing.Micro };
        var all = new CheckBox { Content = "全选", IsChecked = objects.All(g => IsObjectShown(g.ObjectId)) };
        list.Children.Add(all);
        var checks = objects.Select(g => new CheckBox { Content = LegendItem(g.CaseIndex, g.ObjectId),
            IsChecked = IsObjectShown(g.ObjectId) }).ToArray();
        foreach (var check in checks) list.Children.Add(check);
        all.Click += (_, _) => { foreach (var check in checks) check.IsChecked = all.IsChecked == true; };
        foreach (var check in checks) check.Click += (_, _) => all.IsChecked = checks.All(c => c.IsChecked == true);
        var flyout = new Flyout();
        flyout.Content = new StackPanel { Spacing = EditorSpacing.Sm, Children = {
            new ScrollViewer { Content = list, MaxHeight = 300 },
            AnalysisButton("应用选择", false, () => {
                for (int i = 0; i < objects.Length; i++)
                    if (checks[i].IsChecked == true) _hiddenObjects.Remove(objects[i].ObjectId);
                    else _hiddenObjects.Add(objects[i].ObjectId);
                flyout.Hide(); _analysisChartPage = 0; RenderResults();
            }) } };
        flyout.Opening += (_, _) => {
            for (int i = 0; i < objects.Length; i++) checks[i].IsChecked = IsObjectShown(objects[i].ObjectId);
            all.IsChecked = checks.All(c => c.IsChecked == true);
        };
        var button = new Button { Content = $"对象 ({objects.Count(g => IsObjectShown(g.ObjectId))}/{objects.Length})",
            Flyout = flyout, Margin = new Thickness(EditorSpacing.Micro) };
        TopToolRow.StyleButton(button); row.Children.Add(button);
    }
}