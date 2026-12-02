using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace XuanYu.Editor.UI.Left;

internal static class LeftMenuStyle
{
    public static ContextMenu Create()
    {
        var menu = new ContextMenu
        {
            MinWidth = 184,
            FontFamily = new FontFamily("Microsoft YaHei UI")
        };
        menu.Resources["MenuFlyoutSubItemPopupHorizontalOffset"] = 0d;
        menu.Resources["OverlayCornerRadius"] = EditorControlStyles.Radius;
        return menu;
    }

    public static MenuItem Item(string title, string symbol,
        KeyGesture? shortcut = null) => new()
    {
        Header = title,
        Icon = new Avalonia.Controls.Shapes.Path
        {
            Data = StreamGeometry.Parse(symbol switch
            {
                "＋" => "M8 2 V14 M2 8 H14",
                "✎" => "M3 11 L11 3 L13 5 L5 13 L2 14 Z",
                "×" => "M3 3 L13 13 M13 3 L3 13",
                _ => "M8 1 L14 4.5 V11.5 L8 15 L2 11.5 V4.5 Z " +
                     "M2 4.5 L8 8 L14 4.5 M8 8 V15"
            }),
            Width = EditorControlStyles.IconSize,
            Height = EditorControlStyles.IconSize,
            Stroke = symbol == "×" ? EditorTheme.Error : EditorTheme.TextSub,
            StrokeThickness = 1.5,
            Fill = Brushes.Transparent
        },
        InputGesture = shortcut,
        FontFamily = new FontFamily("Microsoft YaHei UI")
    };

    public static Separator Divider() => new()
    {
        Height = 1,
        Margin = new Thickness(8, 3),
        Background = EditorTheme.Border
    };
}