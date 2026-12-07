using Avalonia;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal static class EditorCanvasGrid
{
    private static readonly IPen Fine = new Pen(EditorTheme.Border, .5);
    private static readonly IPen Major = new Pen(EditorTheme.Border, 1);

    internal static void Draw(DrawingContext context, Rect plot, XyvCamera2D camera)
    {
        var min = camera.ToDocument(new(0, 0));
        var max = camera.ToDocument(new(plot.Width, plot.Height));
        double major = camera.MajorGridStep;
        DrawAxis(context, plot, camera, min.X, max.X, major, true);
        DrawAxis(context, plot, camera, min.Y, max.Y, major, false);
    }

    private static void DrawAxis(DrawingContext context, Rect plot, XyvCamera2D camera,
        double min, double max, double major, bool horizontalAxis)
    {
        double minor = major / 5;
        double start = Math.Ceiling(min / minor);
        int count = (int)Math.Ceiling((max - min) / minor) + 1;
        for (int i = 0; i < count; i++)
        {
            double index = start + i, value = index * minor;
            var pen = index % 5 == 0 ? Major : Fine;
            var p = camera.ToScreen(new(horizontalAxis ? value : 0, horizontalAxis ? 0 : value));
            if (horizontalAxis) context.DrawLine(pen, new Point(p.X + plot.X, plot.Top), new Point(p.X + plot.X, plot.Bottom));
            else context.DrawLine(pen, new Point(plot.Left, p.Y + plot.Y), new Point(plot.Right, p.Y + plot.Y));
        }
    }
}