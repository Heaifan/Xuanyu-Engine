using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorChoicePopup
{
    private ListBoxItem CreateItem(EditorChoiceOption option)
    {
        bool current = !option.IsCommand && option.Label == _current;
        var label = new TextBlock { Text = option.Label, TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center };
        var row = new Grid { ColumnDefinitions = new("*,16") };
        var labels = new StackPanel { Spacing = 2, Margin = new Thickness(0, 3), Children = { label } };
        if (!string.IsNullOrEmpty(option.Detail)) labels.Children.Add(new TextBlock { Text = option.Detail,
            FontSize = 10, Foreground = EditorTheme.TextSub, TextTrimming = TextTrimming.CharacterEllipsis });
        row.Children.Add(labels);
        if (current)
        {
            var check = new PathIcon { Data = Geometry.Parse("M0 4 L2 2 L5 5 L10 0 L12 2 L5 9 Z"),
                Width = 12, Height = 12, Foreground = EditorTheme.Accent };
            Grid.SetColumn(check, 1); row.Children.Add(check);
        }
        var item = new ListBoxItem { Content = row, Tag = option, MinHeight = EditorSelectionStyles.ItemHeight,
            Padding = new Thickness(8, 0), HorizontalContentAlignment = HorizontalAlignment.Stretch };
        if (option.Detail is not null) ToolTip.SetTip(item, option.Detail);
        item.Tapped += (_, e) => { e.Handled = true; Choose(option); };
        return item;
    }
}
