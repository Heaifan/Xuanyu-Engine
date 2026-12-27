using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private static void AddPropertyDivider(Grid grid, int depth)
    {
        var line = new Border { Height = 1, Background = XylExperimentPalette.GridLine,
            Margin = new Thickness(depth * EditorContainerStyles.TreeIndent + EditorSpacing.Lg, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Bottom, IsHitTestVisible = false };
        Grid.SetColumnSpan(line, 4); grid.Children.Add(line);
    }
    private static Grid GuidedName(Control content, bool last, int depth = 1, bool continuation = false)
    {
        var guide = new LeftTreeGuide(depth, depth == 2 ? [continuation] : [], last);
        var row = new Grid { ColumnDefinitions = new("Auto,*"), Children = { guide } };
        Cell(row, content, 1); return row;
    }
}
