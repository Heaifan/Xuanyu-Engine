using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class EditorInspectorRows
{
    internal static Grid Create(string label, double labelWidth = 80, double height = 26,
        double spacing = 4, double? fontSize = null, Thickness margin = default,
        bool fixedHeight = false)
    {
        var row = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions
            {
                new ColumnDefinition(new GridLength(labelWidth)),
                new ColumnDefinition(new GridLength(1, GridUnitType.Star))
            },
            ColumnSpacing = spacing, Margin = margin, MinHeight = height
        };
        if (fixedHeight) row.Height = height;
        var caption = new TextBlock
        {
            Text = label, Foreground = EditorTheme.TextSub,
            FontSize = fontSize ?? EditorControlStyles.FontSize,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        ToolTip.SetTip(caption, label);
        row.Children.Add(caption);
        return row;
    }
}
