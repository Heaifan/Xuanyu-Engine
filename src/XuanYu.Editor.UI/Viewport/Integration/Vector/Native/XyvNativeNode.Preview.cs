using Avalonia;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvNativeNode
{
    // 预览边界保留透明或隐藏对象的几何，不参与正常绘制与拾取。
    public Rect? GeometryBounds { get; private set; }
    private void MeasureGeometry()
    {
        Rect? bounds = Shape is { } shape ? Pen is { } pen ? shape.GetRenderBounds(pen) : shape.Bounds : null;
        foreach (var child in Children)
            if (child.GeometryBounds is { } b)
            { var mapped = Map(b, child.Matrix); bounds = bounds is { } a ? a.Union(mapped) : mapped; }
        GeometryBounds = bounds;
    }
    public bool HasThumbnailPaint => !Hidden && Opacity > 0 &&
        (ShapeVisible && Shape is not null && (HasPaint(Fill) || HasPaint(Pen?.Brush)) || Children.Any(c => c.HasThumbnailPaint));
    private static bool HasPaint(IBrush? brush) => brush is { Opacity: > 0 } && (brush switch
    {
        SolidColorBrush solid => solid.Color.A > 0,
        GradientBrush gradient => gradient.GradientStops.Any(s => s.Color.A > 0),
        _ => true
    });
    public void DrawOutline(DrawingContext c, IPen pen)
    {
        using var transform = c.PushTransform(AvaloniaMatrix(Matrix));
        if (Shape is { } shape) c.DrawGeometry(null, pen, shape);
        foreach (var child in Children) child.DrawOutline(c, pen);
    }
    public void IncludeSubtree(HashSet<XyvNativeNode> set)
    {
        set.Add(this);
        foreach (var child in Children) child.IncludeSubtree(set);
    }
}