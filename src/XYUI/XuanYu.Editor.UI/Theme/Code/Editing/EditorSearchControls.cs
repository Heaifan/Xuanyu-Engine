using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using AvaloniaEdit.Search;

namespace XuanYu.Editor.UI;

internal static class EditorSearchControls
{
    public static Button Icon(string tip, string geometry, Action action)
    {
        var button = EditorCodeStyles.Icon(tip, geometry, action);
        EditorGhostButtonStyle.Apply(button);
        Compact(button);
        return button;
    }

    public static ToggleButton Expander(SearchPanel owner)
    {
        var button = new ToggleButton { Content = EditorSelectionGlyphs.CreateChevronIcon(false) };
        EditorGhostButtonStyle.Apply(button);
        Compact(button);
        button.Resources["ToggleButtonBackgroundPointerOver"] = EditorButtonPalette.Hover;
        button.Resources["ToggleButtonBackgroundPressed"] = EditorButtonPalette.Pressed;
        button.Resources["ToggleButtonBackgroundChecked"] = EditorButtonPalette.Selected;
        button.Resources["ToggleButtonBackgroundCheckedPointerOver"] = EditorButtonPalette.SelectedHover;
        button.Resources["ToggleButtonBorderBrushPointerOver"] = Brushes.Transparent;
        button.Resources["ToggleButtonBorderBrushPressed"] = Brushes.Transparent;
        button.Resources["ToggleButtonBorderBrushChecked"] = Brushes.Transparent;
        button.Resources["ToggleButtonBorderBrushCheckedPointerOver"] = Brushes.Transparent;
        button.PropertyChanged += (_, e) =>
        {
            if (e.Property == ToggleButton.IsCheckedProperty)
                button.Content = EditorSelectionGlyphs.CreateChevronIcon(button.IsChecked == true);
        };
        button.Bind(ToggleButton.IsCheckedProperty, new Binding(nameof(SearchPanel.IsReplaceMode))
            { Source = owner, Mode = BindingMode.TwoWay });
        ToolTip.SetTip(button, "展开 / 收起替换");
        return button;
    }

    public static Button Options(SearchPanel owner)
    {
        var options = new StackPanel { Spacing = 0, MinWidth = 144 };
        options.Children.Add(Option(owner, "Aa   区分大小写", SearchPanel.MatchCaseProperty));
        options.Children.Add(Option(owner, "ab   全字匹配", SearchPanel.WholeWordsProperty));
        options.Children.Add(Option(owner, ".*   正则表达式", SearchPanel.UseRegexProperty));
        var more = Icon("高级搜索选项", "M3 7H5V9H3Z M7 7H9V9H7Z M11 7H13V9H11Z", () => { });
        var dots = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        for (var i = 0; i < 3; i++)
            dots.Children.Add(new Border { Width = 3, Height = 3, CornerRadius = new CornerRadius(1.5),
                Background = EditorTheme.TextMain });
        more.Content = dots;
        more.Resources["FlyoutPresenterBackground"] = EditorTheme.PanelBg;
        more.Resources["FlyoutBorderThemeBrush"] = EditorTheme.Border;
        more.Resources["FlyoutContentThemePadding"] = new Thickness(4);
        more.Resources["FlyoutThemeMinWidth"] = 0d;
        more.Resources["FlyoutThemeMinHeight"] = 0d;
        more.Flyout = new Flyout { Content = options };
        return more;
    }

    private static CheckBox Option(SearchPanel owner, string label, AvaloniaProperty property)
    {
        var item = new CheckBox { Content = label, Foreground = EditorTheme.TextMain };
        item.Bind(ToggleButton.IsCheckedProperty, new Binding(property.Name)
            { Source = owner, Mode = BindingMode.TwoWay });
        return item;
    }

    private static void Compact(Button button)
    {
        button.Width = button.MinWidth = 22;
        button.Height = button.MinHeight = 24;
        button.Padding = new Thickness(2, 0);
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.VerticalContentAlignment = VerticalAlignment.Center;
    }
}
