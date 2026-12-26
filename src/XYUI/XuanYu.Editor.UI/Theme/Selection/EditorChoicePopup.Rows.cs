using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorChoicePopup
{
    private Control CreateHeader()
    {
        var title = new TextBlock { Text = "选择项目", FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        var close = new Button { Content = EditorIconGlyphs.Create(EditorIconPaths.Close, 12, EditorTheme.TextSub), Width = 24, Height = 24 };
        EditorToolStyles.ApplyButton(close);
        EditorToolStyles.TrackGlyph(close);
        Avalonia.Automation.AutomationProperties.SetName(close, "关闭选择器");
        close.MinWidth = 0; close.MinHeight = 0; close.Padding = new Thickness(0);
        close.Click += (_, _) => _flyout.Hide();
        var header = new Grid { ColumnDefinitions = new("*,Auto"), Children = { title, close } };
        Grid.SetColumn(close, 1);
        return header;
    }

    private ListBoxItem CreateItem(EditorChoiceOption option)
    {
        bool current = !option.IsCommand && option.Label == _current;
        var label = new TextBlock { Text = option.Label, TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center };
        var row = new Grid { ColumnDefinitions = new("28,*,16"), ColumnSpacing = 6 };
        var labels = new StackPanel { Spacing = 2, Margin = new Thickness(0, 3), Children = { label } };
        if (!string.IsNullOrEmpty(option.Detail)) labels.Children.Add(new TextBlock { Text = option.Detail,
            FontSize = 10, Foreground = EditorTheme.TextSub, TextTrimming = TextTrimming.CharacterEllipsis });
        var glyph = new Border { Background = EditorTheme.PanelHeaderBg, CornerRadius = new CornerRadius(3),
            Width = 24, Height = 24, Child = EditorIconGlyphs.Create(option.IsCommand ? EditorIconPaths.Add : option.IconPath, 16, EditorTheme.TextSub) };
        row.Children.Add(glyph); Grid.SetColumn(labels, 1); row.Children.Add(labels);
        if (current)
        {
            var check = new PathIcon { Data = EditorSvgGeometry.Parse("M0 4 L2 2 L5 5 L10 0 L12 2 L5 9 Z"),
                Width = 12, Height = 12, Foreground = EditorTheme.Accent };
            Grid.SetColumn(check, 2); row.Children.Add(check);
        }
        var item = new ListBoxItem { Content = row, Tag = option, MinHeight = 34,
            Padding = new Thickness(8, 0), HorizontalContentAlignment = HorizontalAlignment.Stretch };
        if (option.Detail is not null) ToolTip.SetTip(item, option.Detail);
        item.Tapped += (_, e) => { e.Handled = true; Choose(option); };
        return item;
    }
}
