using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class EditorBreakpointMarker
{
    private static readonly IBrush Red = new SolidColorBrush(Color.Parse("#D63438"));
    private static readonly IBrush Yellow = new SolidColorBrush(Color.Parse("#E3B329"));
    private static readonly IBrush YellowBorder = new SolidColorBrush(Color.Parse("#A47B19"));

    internal static Button CreateButton(bool breakpoint, bool current, Action toggle)
    {
        var button = new Button { Content = Glyph(breakpoint, current) };
        EditorToolStyles.ApplyButton(button);
        button.Width = 20; button.MinWidth = 0; button.Height = button.MinHeight = 26;
        button.Padding = new Thickness(0); button.BorderThickness = new Thickness(0);
        button.HorizontalAlignment = HorizontalAlignment.Center;
        button.VerticalAlignment = VerticalAlignment.Center;
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.VerticalContentAlignment = VerticalAlignment.Center;
        button.Background = button.BorderBrush = Brushes.Transparent;
        button.Resources["ButtonBackgroundPointerOver"] = EditorTheme.Hover;
        button.Resources["ButtonBorderBrushPointerOver"] = Brushes.Transparent;
        button.Resources["ButtonBackgroundPressed"] = EditorTheme.Pressed;
        string label = breakpoint ? "取消断点（F9）" : "设置断点（F9）";
        ToolTip.SetTip(button, current ? "当前执行位置 · " + label : label);
        Avalonia.Automation.AutomationProperties.SetName(button, label);
        button.Click += (_, e) => { e.Handled = true; toggle(); };
        return button;
    }

    internal static Control Glyph(bool breakpoint, bool current, bool showEmpty = true)
    {
        var canvas = new Canvas { Width = 20, Height = 20, IsHitTestVisible = false,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        if (breakpoint || (!current && showEmpty))
        {
            var dot = new Ellipse { Width = 12, Height = 12, StrokeThickness = 1.2,
                Fill = breakpoint ? Red : Brushes.Transparent, Stroke = breakpoint ? Red : EditorTheme.TextMuted,
                Opacity = breakpoint ? 1 : .48 };
            Canvas.SetLeft(dot, current ? 0 : 4); Canvas.SetTop(dot, 4); canvas.Children.Add(dot);
        }
        if (current)
        {
            var arrow = new Avalonia.Controls.Shapes.Path
            {
                Data = EditorSvgGeometry.Parse("M1 5H7V1L15 8L7 15V11H1Z"), Fill = Yellow,
                Stroke = YellowBorder, StrokeThickness = .8, Width = 16, Height = 16, Stretch = Stretch.Uniform
            };
            Canvas.SetLeft(arrow, breakpoint ? 4 : 2); Canvas.SetTop(arrow, 2); canvas.Children.Add(arrow);
        }
        return canvas;
    }
}