using System.Globalization;
using Avalonia;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas
{
    private static readonly IBrush OutsidePage = new SolidColorBrush(Color.Parse("#E7EBF0"));
    private static readonly IPen Fine = new Pen(EditorTheme.Border, .5);
    private static readonly IPen Major = new Pen(EditorTheme.Border, 1);
    private static readonly Typeface RulerFont = new(new FontFamily("Microsoft YaHei UI"));

    private int[] _focusLayers = [];
    private double _focusOutside = .25;
    public void SetLayerFocus(int[] indices, double outside = .25)
    { _focusLayers = indices; _focusOutside = outside; InvalidateVisual(); }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        context.FillRectangle(EditorTheme.PanelHeaderBg, new Rect(Bounds.Size));
        var plot = Plot;
        if (plot.Width <= 0 || plot.Height <= 0) return;
        var min = _camera.ToDocument(new(0, 0));
        var max = _camera.ToDocument(new(plot.Width, plot.Height));
        var page = new Rect(Project(_box.X, _box.Y), Project((double)_box.X + _box.Width, (double)_box.Y + _box.Height));
        var extent = WorkspaceBounds;
        var workspace = new Rect(Project(extent.Left, extent.Top), Project(extent.Right, extent.Bottom));
        double major = _camera.MajorGridStep;
        using (context.PushClip(plot))
        {
            context.FillRectangle(OutsidePage, plot);
            context.DrawRectangle(EditorTheme.PanelBg, Major, workspace);
            if (ShowGrid)
            {
                using var pageClip = context.PushClip(workspace);
                DrawGrid(context, plot, min.X, max.X, major, true);
                DrawGrid(context, plot, min.Y, max.Y, major, false);
            }
            context.DrawRectangle(null, Major, page);
            var origin = Project(0, 0);
            var matrix = new Matrix(_camera.Scale, 0, 0, _camera.Scale, origin.X, origin.Y);
            var scene = _gestureDrawing ?? _drawing;
            if (_focusLayers.Length > 0) scene?.DrawLayerFocus(context, matrix, _focusLayers, _focusOutside);
            else scene?.Draw(context, matrix);
            DrawSelection(context);
            DrawBoxSelection(context);
            if ((_gestureDrawing ?? _drawing) is not { HasDrawable: true }) Label(context, "空画布 · 从左侧添加图元", new Point(plot.Left + 8, plot.Top + 5));
            DrawAssetDrop(context);
        }
        using (context.PushClip(new Rect(Ruler, 0, plot.Width, 24)))
            DrawRuler(context, min.X, max.X, major, true);
        using (context.PushClip(new Rect(0, 24, Ruler, plot.Height)))
            DrawRuler(context, min.Y, max.Y, major, false);
        context.DrawLine(Major, new Point(Ruler, 0), new Point(Ruler, Bounds.Height));
        context.DrawLine(Major, new Point(0, 24), new Point(Bounds.Width, 24));
    }

    private void DrawGrid(DrawingContext context, Rect plot, double min, double max, double major, bool horizontalAxis)
    {
        double minor = major / 5;
        double start = Math.Ceiling(min / minor);
        int count = (int)Math.Ceiling((max - min) / minor) + 1;
        for (int i = 0; i < count; i++)
        {
            double index = start + i, value = index * minor;
            var pen = index % 5 == 0 ? Major : Fine;
            var p = Project(horizontalAxis ? value : 0, horizontalAxis ? 0 : value);
            if (horizontalAxis) context.DrawLine(pen, new Point(p.X, plot.Top), new Point(p.X, plot.Bottom));
            else context.DrawLine(pen, new Point(plot.Left, p.Y), new Point(plot.Right, p.Y));
        }
    }

    private void DrawRuler(DrawingContext context, double min, double max, double step, bool horizontal)
    {
        double start = Math.Ceiling(min / step);
        int count = (int)Math.Ceiling((max - min) / step) + 1;
        for (int i = 0; i < count; i++)
        {
            double value = (start + i) * step;
            var p = Project(horizontal ? value : 0, horizontal ? 0 : value);
            string text = value.ToString("G6", CultureInfo.InvariantCulture);
            if (horizontal)
            {
                context.DrawLine(Major, new Point(p.X, 17), new Point(p.X, 24));
                Label(context, text, new Point(p.X + 2, 2));
            }
            else
            {
                context.DrawLine(Major, new Point(Ruler - 6, p.Y), new Point(Ruler, p.Y));
                Label(context, text, new Point(2, p.Y + 2));
            }
        }
    }

    private static void Label(DrawingContext context, string text, Point origin) => context.DrawText(
        new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, RulerFont, 10, EditorTheme.TextSub), origin);
}