using Avalonia.Controls;
using Avalonia.Media;
using SvgPath = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

internal static class TileMonitorSvgIcons
{
    private const string Root = "avares://XuanYu.Editor.UI/Assets/Monitor/";

    public static Control Create(string name)
    {
        var geometry = EditorSvgGeometry.Load(new Uri(Root + name + ".svg"));
        return new SvgPath
        {
            Data = geometry, Width = 17, Height = 17,
            Stroke = EditorTheme.TextMain, StrokeThickness = 1.8,
            StrokeLineCap = PenLineCap.Round,
            StrokeJoin = PenLineJoin.Round,
            Stretch = Stretch.Uniform,
            Fill = Brushes.Transparent,
            IsHitTestVisible = false
        };
    }
}