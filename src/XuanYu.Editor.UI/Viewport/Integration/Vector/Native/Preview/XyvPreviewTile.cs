using Avalonia;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class XyvPreviewTile
{
    private static readonly IBrush Tile = new SolidColorBrush(Color.Parse("#E1E6EC"));
    public static void Draw(DrawingContext c, Rect rect, XyvNativeScene? scene, int index, string kind, string? color = null, IBrush? resource = null)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        using var clip = c.PushClip(rect);
        c.FillRectangle(EditorTheme.PanelBg, rect);
        double cell = Math.Max(3, rect.Width / 5);
        for (int y = 0; y * cell < rect.Height; y++)
            for (int x = 0; x * cell < rect.Width; x++)
                if ((x + y) % 2 == 0) c.FillRectangle(Tile, new Rect(rect.X + x * cell, rect.Y + y * cell, cell, cell));
        if (scene is not null && scene.ThumbnailBounds(index) is { Width: > 0, Height: > 0 } b)
        {
            double scale = Math.Min(rect.Width / b.Width, rect.Height / b.Height) * .85;
            scene.DrawThumbnail(c, new Matrix(scale, 0, 0, scale, rect.Center.X - b.Center.X * scale, rect.Center.Y - b.Center.Y * scale), index);
            return;
        }
        var pen = new Pen(EditorTheme.TextSub, 1.2); double w = rect.Width, h = rect.Height;
        var inset = new Rect(rect.X + w * .2, rect.Y + h * .25, w * .6, h * .5);
        if (kind is "stop-color" or "stop-opacity" or "linearGradient" or "radialGradient")
        {
            IBrush brush = resource ?? EditorTheme.Accent;
            if (resource is null && color is not null && Color.TryParse(color, out var parsed)) brush = new SolidColorBrush(parsed);
            c.DrawRectangle(brush, pen, inset);
            if (resource is null) c.DrawLine(pen, inset.TopLeft, inset.BottomRight);
        }
        else if (kind is "g" or "svg") c.DrawRectangle(null, pen, inset, 2, 2);
        else if (kind is "circle" or "ellipse" or "opacity") c.DrawEllipse(null, pen, inset);
        else if (kind is "motion" or "d" or "path")
        { c.DrawLine(pen, inset.BottomLeft, inset.Center); c.DrawLine(pen, inset.Center, inset.TopRight); }
        else { c.DrawRectangle(null, pen, inset); c.DrawLine(pen, inset.TopLeft, inset.BottomRight); }
    }
}