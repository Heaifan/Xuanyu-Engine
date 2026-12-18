using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvNativeCompiler
{
    private IBrush Pattern(XElement e,Rect bounds,double opacity)
    {
        Check(e,"x y width height patternUnits patternContentUnits");
        if (A(e,"patternUnits","objectBoundingBox")!="userSpaceOnUse" || A(e,"patternContentUnits","userSpaceOnUse")!="userSpaceOnUse")
            throw new InvalidDataException("目前 pattern 仅支持 userSpaceOnUse。");
        double x=N(e,"x"),y=N(e,"y"),w=N(e,"width"),h=N(e,"height");
        if (w<=0 || h<=0) throw new InvalidDataException("无效 pattern 尺寸。");
        var drawing=new DrawingGroup();
        // 透明边界固定源图块尺寸，不能让图案内容的包围盒改变平铺周期。
        drawing.Children.Add(new GeometryDrawing { Geometry=new RectangleGeometry(new Rect(0,0,w,h)),Brush=Brushes.Transparent });
        var style=new XyvNativeStyle(e,null,"x y width height patternUnits patternContentUnits");
        foreach (var child in e.Elements().Where(IsLayer))
        {
            var node=Visit(child,style);
            if (node.Shape is not { } shape || node.Clip is not null || node.Effect is not null || node.Children.Length>0)
                throw new InvalidDataException("暂不支持 pattern 中的复杂分组或效果。");
            var group=new DrawingGroup { Transform=new MatrixTransform(XyvNativeNode.AvaloniaMatrix(node.Matrix)),
                OpacityMask=node.Opacity<1 ? new SolidColorBrush(Colors.White,node.Opacity) : null };
            group.Children.Add(new GeometryDrawing { Geometry=shape,Brush=node.Fill,Pen=node.Pen });
            drawing.Children.Add(group);
        }
        return new DrawingBrush { Drawing=drawing,TileMode=TileMode.Tile,Stretch=Stretch.Fill,Opacity=opacity,
            SourceRect=new RelativeRect(0,0,w,h,RelativeUnit.Absolute),
            DestinationRect=new RelativeRect(x-bounds.X,y-bounds.Y,w,h,RelativeUnit.Absolute) };
    }
}