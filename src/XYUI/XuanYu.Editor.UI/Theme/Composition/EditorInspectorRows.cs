using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class EditorInspectorRows
{
    internal static Grid Create(string label, double? labelWidth = null, double? height = null,
        double? spacing = null, double? fontSize = null, Thickness margin = default,
        bool fixedHeight = false)
    {
        double rowHeight = height ?? EditorControlStyles.Height;
        var row = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions
            {
                new ColumnDefinition(new GridLength(labelWidth ?? EditorSpacing.InspectorLabelWidth)),
                new ColumnDefinition(new GridLength(1, GridUnitType.Star))
            },
            ColumnSpacing = spacing ?? EditorSpacing.InspectorLabelControlGap,
            Margin = margin,
            MinHeight = rowHeight
        };
        if (fixedHeight) row.Height = rowHeight;
        var caption = new TextBlock
        {
            Text = label, Foreground = EditorTheme.TextSub,
            FontFamily = EditorFontStyles.Ui,
            FontSize = fontSize ?? EditorControlStyles.FontSize,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        ToolTip.SetTip(caption, label);
        row.Children.Add(caption);
        return row;
    }
}
