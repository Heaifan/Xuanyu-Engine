using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed class XyvGrid : Control
{
    private static readonly IPen Fine = new Pen(EditorTheme.Border, .5);
    private static readonly IPen Major = new Pen(EditorTheme.Border, 1);

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        for (int x = 0; x < Bounds.Width; x += 20)
            context.DrawLine(x % 100 == 0 ? Major : Fine, new Point(x, 0), new Point(x, Bounds.Height));
        for (int y = 0; y < Bounds.Height; y += 20)
            context.DrawLine(y % 100 == 0 ? Major : Fine, new Point(0, y), new Point(Bounds.Width, y));
    }
}