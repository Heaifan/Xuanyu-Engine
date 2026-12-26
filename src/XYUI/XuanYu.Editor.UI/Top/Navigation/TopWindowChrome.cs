using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class TopWindowChrome
{
    internal static Control Create(Window owner, Grid titleRow)
    {
        owner.WindowDecorations = WindowDecorations.BorderOnly;
        titleRow.Background = Brushes.Transparent;
        titleRow.PointerPressed += (_, e) =>
        {
            if (!ReferenceEquals(e.Source, titleRow) ||
                !e.GetCurrentPoint(titleRow).Properties.IsLeftButtonPressed) return;
            if (e.ClickCount == 2) ToggleMaximize(owner);
            else owner.BeginMoveDrag(e);
            e.Handled = true;
        };
        var minimize = Button(EditorIconPaths.Minus, "最小化", () => owner.WindowState = WindowState.Minimized);
        var maximize = Button(EditorIconPaths.Maximize, "最大化 / 还原", () => ToggleMaximize(owner));
        var close = Button(EditorIconPaths.Close, "关闭", () => owner.Close());
        return new StackPanel { Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center, Spacing = 2,
            Children = { minimize, maximize, close } };
    }

    private static void ToggleMaximize(Window owner) =>
        owner.WindowState = owner.WindowState == WindowState.Maximized
            ? WindowState.Normal : WindowState.Maximized;

    private static Button Button(string content, string label, Action action)
    {
        Control glyph = content == EditorIconPaths.Minus
            ? new Border { Width = 12, Height = 2, CornerRadius = new CornerRadius(1), Background = EditorTheme.TextSub }
            : EditorIconGlyphs.Create(content, 12, EditorTheme.TextSub);
        var button = new Button { Content = glyph };
        EditorControlStyles.ApplyButton(button);
        EditorGhostButtonStyle.Apply(button);
        button.Width = button.MinWidth = 32;
        button.Height = button.MinHeight = 28;
        button.Padding = new Thickness(0);
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        EditorToolStyles.TrackGlyph(button);
        ToolTip.SetTip(button, label);
        Avalonia.Automation.AutomationProperties.SetName(button, label);
        button.Click += (_, _) => action();
        return button;
    }
}