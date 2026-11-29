using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed class XyvThumbnail(XyvNativeScene drawing,int index=-1) : Control
{
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (drawing.ThumbnailBounds(index) is not { Width: >0, Height: >0 } b) return;
        double scale=Math.Min(Bounds.Width/b.Width,Bounds.Height/b.Height)*.9;
        if (scale<=0) return;
        drawing.Draw(context,new Matrix(scale,0,0,scale,Bounds.Width/2-b.Center.X*scale,Bounds.Height/2-b.Center.Y*scale),index);
    }
}