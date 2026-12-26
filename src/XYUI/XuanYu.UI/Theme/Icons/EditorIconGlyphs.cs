using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

public static class EditorIconGlyphs
{
    public static Control Create(string data, double size, IBrush? brush, double stroke = 1.3)
    {
        if (data == EditorIconPaths.More || data == EditorIconPaths.Debug || data == EditorIconPaths.Puzzle ||
            data == EditorIconPaths.Pause || data == EditorIconPaths.Step)
            return Shape(data, size, brush, 0, true);
        bool port = data == EditorIconPaths.AddInput || data == EditorIconPaths.AddOutput;
        string? fill = data switch
        {
            EditorIconPaths.Focus => EditorIconPaths.FocusFill,
            EditorIconPaths.Sculpt => EditorIconPaths.SculptFill,
            EditorIconPaths.NodeEdit => EditorIconPaths.NodeEditFill,
            EditorIconPaths.SmoothGround => EditorIconPaths.SmoothGroundFill,
            EditorIconPaths.Float => EditorIconPaths.FloatFill,
            EditorIconPaths.Curve => EditorIconPaths.CurveFill,
            EditorIconPaths.Convert => EditorIconPaths.ConvertFill,
            EditorIconPaths.AddInput => EditorIconPaths.AddInputPlus,
            EditorIconPaths.AddOutput => EditorIconPaths.AddOutputPlus,
            _ => null
        };
        if (fill is null)
            return Shape(data, size, brush, stroke, false);

        var canvas = new Canvas { Width = 26, Height = 26, IsHitTestVisible = false };
        string outlineData = data switch
        {
            EditorIconPaths.Float => EditorIconPaths.Integer,
            EditorIconPaths.AddInput => EditorIconPaths.AddInputOutline,
            EditorIconPaths.AddOutput => EditorIconPaths.AddOutputOutline,
            _ => data
        };
        var outline = Shape(outlineData, 24, brush, stroke * 1.5, false);
        var solid = Shape(fill, 24, brush, port ? stroke * 1.7 : 0, !port);
        foreach (var layer in new[] { outline, solid })
        {
            layer.Stretch = Stretch.None;
            Canvas.SetLeft(layer, 1); Canvas.SetTop(layer, 1);
            canvas.Children.Add(layer);
        }
        return new Viewbox { Width = size, Height = size, Child = canvas, Stretch = Stretch.Uniform,
            VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
    }

    private static Path Shape(string data, double size, IBrush? brush, double stroke, bool filled) => new()
    {
        Data = EditorSvgGeometry.Parse(data), Width = size, Height = size, Stretch = Stretch.Uniform,
        Stroke = filled ? null : brush, StrokeThickness = stroke,
        Fill = filled ? brush : Brushes.Transparent, Tag = filled,
        StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round,
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        IsHitTestVisible = false
    };

    internal static void Paint(Path icon, IBrush? brush)
    {
        if (icon.Tag is true) icon.Fill = brush;
        else icon.Stroke = brush;
    }

    internal static void Paint(Viewbox icon, IBrush? brush)
    {
        if (icon.Child is not Canvas canvas) return;
        foreach (var child in canvas.Children)
            if (child is Path layer) Paint(layer, brush);
    }
}
