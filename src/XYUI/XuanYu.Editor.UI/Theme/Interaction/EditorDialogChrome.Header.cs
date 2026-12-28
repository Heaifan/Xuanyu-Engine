using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static partial class EditorDialogChrome
{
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

}
