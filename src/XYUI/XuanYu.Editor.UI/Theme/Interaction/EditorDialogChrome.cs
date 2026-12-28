using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class EditorDialogChrome
{
    internal const double TitleHeight = 30;

    internal static Border Frame(Window window, Control content, Action? close = null, bool showWindowState = false)
    {
        // 可调整大小的工具窗口保留原生 resize border，不再显示系统标题栏。
        window.WindowDecorations = window.CanResize ? WindowDecorations.BorderOnly : WindowDecorations.None;
        var layout = new Grid { RowDefinitions = new($"{TitleHeight},*") };
        layout.Children.Add(Header(window, close ?? (() => window.Close()), showWindowState));
        Grid.SetRow(content, 1);
        layout.Children.Add(content);
        return new Border { Child = layout, Background = EditorTheme.PanelBg,
            BorderBrush = EditorTheme.Border, BorderThickness = EditorControlStyles.BorderThicknessStandard,
            CornerRadius = EditorControlStyles.RadiusStandard, ClipToBounds = true };
    }

    private static Control Header(Window window, Action close, bool showWindowState)
    {
        var title = new Border { Background = Brushes.Transparent, Padding = new Thickness(12, 0, 6, 0),
            Child = new TextBlock { Text = window.Title, FontSize = EditorControlStyles.FontSize,
                Foreground = EditorTheme.TextMain, FontWeight = FontWeight.SemiBold,
                VerticalAlignment = VerticalAlignment.Center } };
        title.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(title).Properties.IsLeftButtonPressed) window.BeginMoveDrag(e);
        };
        var button = new Button { Content = EditorIconGlyphs.Create(EditorIconPaths.Close, 12, EditorButtonPalette.Foreground), Width = 28, MinWidth = 28, Height = 28, MinHeight = 28,
            Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center };
        EditorGhostButtonStyle.Apply(button);
        EditorToolStyles.TrackGlyph(button);
        ToolTip.SetTip(button, "关闭");
        Avalonia.Automation.AutomationProperties.SetName(button, "关闭");
        button.Click += (_, _) => close();
        var grid = new Grid { ColumnDefinitions = new(showWindowState ? "*,Auto,Auto" : "*,Auto"), Children = { title } };
        if (showWindowState)
        {
            const string restorePath = "M8 2H22V16H8Z M2 8H16V22H2Z";
            var stateButton = new Button
            {
                Content = EditorIconGlyphs.Create(window.WindowState == WindowState.Maximized
                    ? restorePath : EditorIconPaths.Maximize, 12, EditorButtonPalette.Foreground),
                Width = 28, MinWidth = 28, Height = 28, MinHeight = 28,
                Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0),
                HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            EditorGhostButtonStyle.Apply(stateButton);
            EditorToolStyles.TrackGlyph(stateButton);
            void RefreshWindowState()
            {
                bool maximized = window.WindowState == WindowState.Maximized;
                stateButton.Content = EditorIconGlyphs.Create(maximized ? restorePath : EditorIconPaths.Maximize,
                    12, EditorButtonPalette.Foreground);
                ToolTip.SetTip(stateButton, maximized ? "还原" : "最大化");
                Avalonia.Automation.AutomationProperties.SetName(stateButton, maximized ? "还原窗口" : "最大化窗口");
            }
            stateButton.Click += (_, _) =>
            {
                window.WindowState = window.WindowState == WindowState.Maximized
                    ? WindowState.Normal : WindowState.Maximized;
                RefreshWindowState();
            };
            window.PropertyChanged += (_, e) =>
            {
                if (e.Property == Window.WindowStateProperty) RefreshWindowState();
            };
            Grid.SetColumn(stateButton, 1);
            grid.Children.Add(stateButton);
            RefreshWindowState();
        }
        Grid.SetColumn(button, showWindowState ? 2 : 1); grid.Children.Add(button);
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
        primary.Focusable = true; EditorPrimaryButtonStyle.Apply(primary);
        row.Children.Add(primary);
        return row;
    }
}