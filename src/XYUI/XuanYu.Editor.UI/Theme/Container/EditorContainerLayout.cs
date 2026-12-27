using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal static class EditorContainerLayout
{
    internal static Border Frame(Control child) => new()
    {
        Child = child, Background = EditorTheme.PanelBg,
        BorderBrush = EditorTheme.Border, BorderThickness = EditorControlStyles.BorderThicknessStandard,
        CornerRadius = EditorControlStyles.RadiusStandard
    };

    internal static Border Section(string title, Control child)
    {
        var grid = new Grid { RowDefinitions = new("Auto,*") };
        grid.Children.Add(WorkspacePanelHeader.Create(title));
        Grid.SetRow(child, 1); grid.Children.Add(child);
        return Frame(grid);
    }

    internal static Border Divider(double height = 20) => new()
    {
        Width = 1, Height = height, Background = EditorTheme.Border,
        VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(-0.5, 0)
    };

    internal static Border ToolbarDivider() => new()
    {
        Width = 1, Height = 24, Background = EditorTheme.Border,
        VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(-0.5, 0)
    };

    internal static void ConfigureFoldHeader(Button button)
    {
        EditorControlStyles.ApplyButton(button);
        button.Height = button.MinHeight = EditorContainerStyles.HeaderHeight;
        button.Padding = new Thickness(8, 0);
        button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        button.Background = EditorTheme.PanelHeaderBg;
        button.Foreground = EditorTheme.TextMain;
        button.BorderBrush = EditorTheme.Border;
        button.BorderThickness = new Thickness(0, 0, 0, 1);
        button.CornerRadius = EditorControlStyles.RadiusFlush;
        button.Resources["ButtonBackgroundPointerOver"] = EditorTheme.Hover;
        button.Resources["ButtonBorderBrushPointerOver"] = EditorTheme.Border;
        button.Resources["ButtonBackgroundPressed"] = EditorTheme.Pressed;
        button.Resources["ButtonBorderBrushPressed"] = EditorTheme.Border;
    }

    internal static Control FoldCaption(string title, bool expanded)
    {
        var icon = EditorSelectionGlyphs.CreateChevronIcon(expanded);
        var text = new TextBlock { Text = title, FontSize = EditorControlStyles.FontSize,
            FontWeight = FontWeight.SemiBold, Foreground = EditorTheme.TextMain,
            VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        var grid = new Grid { ColumnDefinitions = new("14,*"), ColumnSpacing = EditorSpacing.Xs,
            VerticalAlignment = VerticalAlignment.Center, Children = { icon } };
        Grid.SetColumn(text, 1); grid.Children.Add(text);
        return grid;
    }
}