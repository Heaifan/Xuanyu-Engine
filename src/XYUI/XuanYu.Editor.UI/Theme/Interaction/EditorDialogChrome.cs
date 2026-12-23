using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

internal static class EditorDialogChrome
{
    internal const double TitleHeight = 30;

    internal static Border Frame(Window window, Control content, Action? close = null)
    {
        // 可调整大小的工具窗口保留原生 resize border，不再显示系统标题栏。
        window.WindowDecorations = window.CanResize ? WindowDecorations.BorderOnly : WindowDecorations.None;
        var layout = new Grid { RowDefinitions = new($"{TitleHeight},*") };
        layout.Children.Add(Header(window, close ?? (() => window.Close())));
        Grid.SetRow(content, 1);
        layout.Children.Add(content);
        return new Border { Child = layout, Background = EditorTheme.PanelBg,
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1),
            CornerRadius = EditorControlStyles.Radius, ClipToBounds = true };
    }

    private static Control Header(Window window, Action close)
    {
        var title = new Border { Background = Brushes.Transparent, Padding = new Thickness(12, 0, 6, 0),
            Child = new TextBlock { Text = window.Title, FontSize = EditorControlStyles.FontSize,
                Foreground = EditorTheme.TextMain, FontWeight = FontWeight.SemiBold,
                VerticalAlignment = VerticalAlignment.Center } };
        title.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(title).Properties.IsLeftButtonPressed) window.BeginMoveDrag(e);
        };
        var button = new Button { Content = new Path { Data = StreamGeometry.Parse("M2 2 L10 10 M10 2 L2 10"),
            Width = 12, Height = 12, Stretch = Stretch.Uniform, StrokeThickness = 1.3,
            Stroke = EditorTheme.TextSub }, Width = 28, MinWidth = 28, Height = 28, MinHeight = 28,
            Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center };
        button.Resources["ButtonBackgroundPointerOver"] = EditorTheme.Hover;
        button.Resources["ButtonBackgroundPressed"] = EditorTheme.Pressed;
        ToolTip.SetTip(button, "关闭");
        Avalonia.Automation.AutomationProperties.SetName(button, "关闭");
        button.Click += (_, _) => close();
        var grid = new Grid { ColumnDefinitions = new("*,Auto"), Children = { title } };
        Grid.SetColumn(button, 1); grid.Children.Add(button);
        return new Border { Child = grid, Background = EditorTheme.PanelHeaderBg,
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(0, 0, 4, 0) };
    }

    internal static Button ActionButton(string text, Action action)
    {
        var button = new Button { Content = text };
        button.Click += (_, _) => action();
        return button;
    }

    internal static StackPanel Actions(Button primary, Button? cancel = null)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right };
        if (cancel is not null)
        {
            EditorControlStyles.ApplyButton(cancel); cancel.MinWidth = Math.Max(64, cancel.MinWidth); cancel.Focusable = true;
            row.Children.Add(cancel);
        }
        EditorControlStyles.ApplyButton(primary); primary.MinWidth = Math.Max(64, primary.MinWidth);
        primary.Focusable = true; primary.Background = EditorButtonPalette.Primary;
        primary.Foreground = EditorButtonPalette.PrimaryForeground; primary.BorderBrush = EditorButtonPalette.Primary;
        primary.Resources["ButtonBackgroundPointerOver"] = EditorButtonPalette.PrimaryHover;
        primary.Resources["ButtonBackgroundPressed"] = EditorButtonPalette.PrimaryPressed;
        primary.Resources["ButtonForegroundPointerOver"] = EditorButtonPalette.PrimaryForeground;
        primary.Resources["ButtonForegroundPressed"] = EditorButtonPalette.PrimaryForeground;
        primary.Resources["ButtonBorderBrushPointerOver"] = EditorButtonPalette.PrimaryHover;
        primary.Resources["ButtonBorderBrushPressed"] = EditorButtonPalette.PrimaryPressed;
        row.Children.Add(primary);
        return row;
    }
}