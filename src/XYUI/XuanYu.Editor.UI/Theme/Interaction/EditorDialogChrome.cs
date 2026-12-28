using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static partial class EditorDialogChrome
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