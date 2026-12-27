using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI.Right;

internal sealed partial class RightTerrainInspector
{
    private StackPanel _groupRows = null!;
    private void AddGroup(string title, bool expanded, Action toggle)
    {
        var group = new RightPropertyGroup(title);
        group.SetExpanded(expanded);
        group.ExpandedChanged += _ => { toggle(); Refresh(); };
        AddGroupControl(group);
        _groupRows = group.Rows;
    }

    private void AddGroupControl(RightPropertyGroup group)
    {
        group.Margin = new Thickness(EditorSpacing.InspectorPadding, EditorInspectorStyles.GroupGap / 2);
        _rows.Children.Add(group);
    }

    private void AddPair(string name, string value)
    {
        var row = EditorInspectorRows.Create(name, height: 24, fontSize: 11,
            margin: new Thickness(EditorSpacing.InspectorPadding, 0));
        var data = new TextBlock
        {
            Text = value,
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
            Foreground = EditorTheme.TextMain,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        };
        Grid.SetColumn(data, 1);
        row.Children.Add(data);
        _groupRows.Children.Add(row);
    }
}