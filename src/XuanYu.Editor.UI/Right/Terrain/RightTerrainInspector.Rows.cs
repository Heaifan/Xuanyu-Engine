using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI.Right;

internal sealed partial class RightTerrainInspector
{
    private void AddGroup(string title, bool expanded, Action toggle)
    {
        var row = EditorInspectorStyles.Heading(title, expanded);
        row.Click += (_, _) => { toggle(); Refresh(); };
        _rows.Children.Add(row);
    }

    private void AddPair(string name, string value)
    {
        var row = new Grid
        {
            ColumnDefinitions = new("74,*"), ColumnSpacing = 4,
            MinHeight = 24
        };
        var label = new TextBlock
        {
            Text = name,
            FontSize = 11,
            Foreground = EditorTheme.TextSub,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        };
        ToolTip.SetTip(label, name);
        var data = new TextBlock
        {
            Text = value,
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
            Foreground = EditorTheme.TextMain,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        };
        Grid.SetColumn(data, 1);
        row.Children.Add(label);
        row.Children.Add(data);
        _rows.Children.Add(row);
    }
}