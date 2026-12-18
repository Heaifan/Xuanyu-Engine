using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed class XyvThumbnail(XyvNativeScene? drawing, int index = -1, string kind = "svg", string? color = null, IBrush? resource = null) : Control
{
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        XyvPreviewTile.Draw(context, new Rect(Bounds.Size), drawing, index, kind, color, resource);
    }
}