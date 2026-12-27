using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private static readonly string[] ObjectColors = ["#3979BC", "#C46B26", "#27866B", "#8057B5", "#B94A4A", "#168A99", "#9A6B21", "#AD5389"];
    private XylExperimentPlotLegend[] _plotExportLegend = [];

    private IBrush ObjectInk(Guid? id)
    {
        if (id is null) return new SolidColorBrush(Color.Parse("#65748A"));
        int index = Array.FindIndex(_session.ResultState!.Objects, o => o.Object.Id == id);
        if (index < 0) return XylExperimentPalette.Object.Accent;
        if (index < ObjectColors.Length) return new SolidColorBrush(Color.Parse(ObjectColors[index]));
        double h = (index * 137.508 % 360) / 60;
        double c = .65, x = c * (1 - Math.Abs(h % 2 - 1)), m = .10;
        (double r, double g, double b) = (int)h switch
        { 0 => (c, x, 0d), 1 => (x, c, 0d), 2 => (0d, c, x), 3 => (0d, x, c), 4 => (x, 0d, c), _ => (c, 0d, x) };
        return new SolidColorBrush(Color.FromRgb((byte)((r + m) * 255), (byte)((g + m) * 255), (byte)((b + m) * 255)));
    }

    private void AddObjectLegend(WrapPanel tools, IEnumerable<(int CaseIndex, Guid? ObjectId)> groups)
    {
        var entries = groups.DistinctBy(g => g.ObjectId).ToArray();
        _plotExportLegend = entries.Select(g => new XylExperimentPlotLegend(AnalysisGroupName(g.CaseIndex, g.ObjectId), ObjectInk(g.ObjectId))).ToArray();
        if (entries.Length <= 3)
        {
            foreach (var group in entries) tools.Children.Add(LegendItem(group.CaseIndex, group.ObjectId));
            return;
        }
        var list = new StackPanel { Spacing = EditorSpacing.Xs };
        foreach (var group in entries) list.Children.Add(LegendItem(group.CaseIndex, group.ObjectId));
        var button = new Button { Content = $"图例 ({entries.Length})", Margin = new Thickness(EditorSpacing.Micro),
            Flyout = new Flyout { Content = new ScrollViewer { Content = list, MaxHeight = 300 } } };
        TopToolRow.StyleButton(button); tools.Children.Add(button);
    }

    private Control LegendItem(int caseIndex, Guid? objectId)
    {
        string name = _session.ResultState!.Objects.FirstOrDefault(o => o.Object.Id == objectId)?.Object.Name ?? "无对象";
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Micro, VerticalAlignment = VerticalAlignment.Center,
            Children = { new Border { Width = 10, Height = 10, Background = ObjectInk(objectId), VerticalAlignment = VerticalAlignment.Center },
                AnalysisLabel($"#{caseIndex + 1} {name}") } };
        ToolTip.SetTip(row, AnalysisGroupName(caseIndex, objectId)); return row;
    }
}