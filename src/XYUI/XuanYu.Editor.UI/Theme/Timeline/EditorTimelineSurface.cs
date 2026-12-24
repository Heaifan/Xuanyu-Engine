using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal abstract class EditorTimelineSurface : Control
{
    protected const double TimeHeaderHeight = 30;
    private static readonly Typeface TimeFont = new(EditorFontStyles.Ui);
    private static readonly Pen TimeGrid = new(EditorTheme.Border, 1);
    private static readonly Pen TimeMinor = new(EditorTheme.Border, .7);
    private static readonly Pen TimeCursor = new(EditorTheme.Accent, 1.5);
    private static readonly Pen TimeReference = new(EditorTheme.TextSub, 1, DashStyle.Dash);

    protected static void DrawTrackRow(DrawingContext context, Rect row, bool group, bool alternate, bool selected = false)
    {
        var fill = selected ? EditorTheme.AccentSoft : group ? EditorTheme.PanelHeaderBg :
            alternate ? EditorTheme.TabIdle : EditorTheme.PanelBg;
        context.FillRectangle(fill, row);
        context.DrawLine(TimeGrid, row.BottomLeft, row.BottomRight);
    }

    protected static void DrawTimeGrid(DrawingContext context, Rect lane, IEnumerable<double> majorX)
    {
        if (lane.Width <= 0 || lane.Height <= 0) return;
        using (context.PushClip(lane))
            foreach (double x in majorX)
                context.DrawLine(TimeGrid, new Point(x, lane.Top), new Point(x, lane.Bottom));
    }

    protected static void DrawTimeHeader(DrawingContext context, Rect header,
        IEnumerable<(double X, string Label)> major, IEnumerable<double> minor)
    {
        if (header.Width <= 0) return;
        using var clip = context.PushClip(header);
        context.FillRectangle(EditorTheme.PanelHeaderBg, header);
        context.DrawLine(TimeGrid, header.BottomLeft, header.BottomRight);
        foreach (double x in minor)
            context.DrawLine(TimeMinor, new Point(x, header.Bottom - 3), new Point(x, header.Bottom));
        double lastEnd = header.Left - 8;
        foreach (var (x, label) in major)
        {
            context.DrawLine(TimeGrid, new Point(x, header.Bottom - 6), new Point(x, header.Bottom));
            var text = TimeText(label, EditorTheme.TextSub);
            if (text.Width > header.Width) continue;
            double left = Math.Clamp(x - text.Width / 2, header.Left, header.Right - text.Width);
            if (left < lastEnd + 8) continue;
            context.DrawText(text, new Point(left, header.Top + 4));
            lastEnd = left + text.Width;
        }
    }

    protected static void DrawTimeCursor(DrawingContext context, Rect header, double bottom,
        double x, string? label, bool reference = false)
    {
        if (header.Width <= 0 || x < header.Left || x > header.Right || bottom < header.Bottom) return;
        using var clip = context.PushClip(new Rect(header.Left, header.Top, header.Width, bottom - header.Top));
        context.DrawLine(reference ? TimeReference : TimeCursor,
            new Point(x, header.Bottom - 8), new Point(x, bottom));
        if (reference) return;
        var marker = new StreamGeometry();
        using (var g = marker.Open())
        {
            g.BeginFigure(new Point(x - 5, header.Bottom - 9), true);
            g.LineTo(new Point(x + 5, header.Bottom - 9));
            g.LineTo(new Point(x, header.Bottom));
            g.EndFigure(true);
        }
        context.DrawGeometry(EditorTheme.Accent, null, marker);
        if (label is not null) DrawTimeCursorLabel(context, header, x, label);
    }

    private static void DrawTimeCursorLabel(DrawingContext context, Rect header, double x, string label)
    {
        var text = TimeText(label, EditorTheme.PanelBg);
        double width = text.Width + 8;
        if (width > header.Width) return;
        double left = Math.Clamp(x - width / 2, header.Left, header.Right - width);
        context.DrawRectangle(EditorTheme.Accent, null, new Rect(left, header.Top + 2, width, 16), 3, 3);
        context.DrawText(text, new Point(left + 4, header.Top + 2));
    }

    private static FormattedText TimeText(string value, IBrush brush) => new(value,
        CultureInfo.InvariantCulture, FlowDirection.LeftToRight, TimeFont, EditorFontStyles.Caption, brush);
}
