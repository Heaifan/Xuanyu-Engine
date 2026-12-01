using System.Numerics;
using Avalonia;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvNativeNode
{
    public Geometry? FixedStrokeShape { get; init; }
    public Matrix3x2 StrokeWorld { get; init; }
    public Matrix3x2 StrokeInverse { get; init; }
    private Rect PaintedBounds(Geometry shape)
    {
        if(Pen is not { } pen) return shape.Bounds;
        if(FixedStrokeShape is not { } fixedShape) return shape.GetRenderBounds(pen);
        var stroke=Map(fixedShape.GetRenderBounds(pen),StrokeInverse);
        return Fill is null?stroke:stroke.Union(shape.Bounds);
    }
    private void DrawShape(DrawingContext context,Geometry shape)
    {
        if(FixedStrokeShape is not { } fixedShape) { context.DrawGeometry(Fill,Pen,shape); return; }
        if(Fill is not null) context.DrawGeometry(Fill,null,shape);
        // 撤销对象世界变换，保留外部视口变换，再以文档单位描边。
        using var inverse=context.PushTransform(AvaloniaMatrix(StrokeInverse));
        context.DrawGeometry(null,Pen,fixedShape);
    }
    private bool HitStroke(Geometry shape,Point local) => Pen is { } pen &&
        (FixedStrokeShape is { } fixedShape?fixedShape.StrokeContains(pen,Transform(local,StrokeWorld)):shape.StrokeContains(pen,local));
}