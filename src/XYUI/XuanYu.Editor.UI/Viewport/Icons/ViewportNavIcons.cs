using Avalonia.Controls;
using Avalonia.Media;
using SvgPath = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

internal static class ViewportNavIcons
{
    public static Control Create(string name)
    {
        string data = name switch
        {
            "zoom" => "M 4,10 A 6,6 0 1 0 16,10 A 6,6 0 1 0 4,10 M 10,7 L 10,13 M 7,10 L 13,10 M 15,15 L 21,21",
            "pan" => "M 8 13 V 5 A 1.5 1.5 0 0 1 11 5 V 11 V 3.5 A 1.5 1.5 0 0 1 14 3.5 V 11 V 5 A 1.5 1.5 0 0 1 17 5 V 12 V 8 A 1.5 1.5 0 0 1 20 8 V 15 C 20 19 17 22 13 22 H 12 C 9 22 7 20 5 17 L 3 14 A 1.7 1.7 0 0 1 5.5 12 L 8 14 Z",
            "camera" => "M 3,8 L 13,8 L 13,17 L 3,17 Z M 13,10 L 20,6 L 20,19 L 13,15 M 6,5 L 10,5",
            "projection" => "M 3,8 L 11,4 L 20,8 L 20,17 L 11,21 L 3,17 Z M 11,4 L 11,21 M 3,8 L 11,12 L 20,8",
            _ => throw new ArgumentOutOfRangeException(nameof(name))
        };
        return new SvgPath
        {
            Data = StreamGeometry.Parse(data), Width = 18, Height = 18,
            Stroke = EditorButtonPalette.Foreground,
            StrokeThickness = 1.7, StrokeLineCap = PenLineCap.Round,
            StrokeJoin = PenLineJoin.Round, Fill = Brushes.Transparent,
            Stretch = Stretch.Uniform, IsHitTestVisible = false
        };
    }
}