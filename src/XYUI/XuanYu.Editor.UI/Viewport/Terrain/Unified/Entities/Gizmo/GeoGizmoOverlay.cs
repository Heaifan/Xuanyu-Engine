using System.Globalization;
using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using XuanYu.Editor.Preview;

namespace XuanYu.Editor.UI;

internal sealed partial class GeoGizmoOverlay : Control
{
    private static readonly IBrush[] ColorsByAxis = [EditorAxisPalette.X, EditorAxisPalette.Y, EditorAxisPalette.Z];
    private static readonly IBrush Active = Brush("#E6B522");
    private static readonly Pen Shadow = new(Brush("#263645"), 5.5);
    private GeoGizmoLayout? _layout;
    private GeoGizmoHandle _active;
    private bool _geographic;
    public GeoGizmoOverlay() { IsHitTestVisible = false; ClipToBounds = true; }
    public void SetFrame(GeoGizmoLayout? layout, GeoGizmoHandle active, bool geographic = true)
    { _layout = layout; _active = active; _geographic = geographic; InvalidateVisual(); }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (_layout is not { } layout) return;
        if (layout.Mode != GeoGizmoMode.Translate) { DrawOrientation(context, layout); return; }
        foreach (var h in layout.Handles.Where(h => h.Points.Length == 4))
        {
            var color = h.Id switch { GeoGizmoHandle.EN => Color.Parse("#307CE9"),
                GeoGizmoHandle.EU => Color.Parse("#31AD58"), _ => Color.Parse("#DF4141") };
            bool selected = h.Id == _active;
            Polygon(context, h.Points, new SolidColorBrush(color, selected ? .75 : _active == GeoGizmoHandle.None ? .28 : .10),
                new Pen(selected ? Active : new SolidColorBrush(color), 1));
        }
        foreach (var h in layout.Handles.Where(h => h.Points.Length == 2))
        {
            int index = h.Id == GeoGizmoHandle.E ? 0 : h.Id == GeoGizmoHandle.N ? 1 : 2;
            using var opacity = context.PushOpacity(_active == GeoGizmoHandle.None || _active.HasFlag(h.Id) ? 1d : .3d);
            var brush = h.Id == _active ? Active : ColorsByAxis[index];
            var tip = h.Points[1];
            var direction = Vector2.Normalize(tip - layout.Center);
            var side = new Vector2(-direction.Y, direction.X) * 5.5f;
            var end = tip - direction * 13;
            context.DrawLine(new Pen(Brush("#263645"), 3.5), Pt(layout.Center), Pt(end));
            context.DrawLine(new Pen(brush, h.Id == _active ? 3 : 2.2), Pt(layout.Center), Pt(end));
            Polygon(context, [tip, end+side, end-side], brush, null);
            var text = new FormattedText(_geographic ? h.Id.ToString() : "XYZ"[index].ToString(), CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, new Typeface(EditorFontStyles.Ui), 12, brush);
            var label = tip + direction * 12;
            context.DrawText(text, new Point(label.X - text.Width/2, label.Y - text.Height/2));
        }
        if (layout.Handles.Any(h => h.Id == GeoGizmoHandle.EN))
        {
            var ring = _active == GeoGizmoHandle.EN ? Active : Brushes.White;
            context.DrawEllipse(null, new Pen(Brush("#465565"), 3), Pt(layout.Center), 7, 7);
            context.DrawEllipse(null, new Pen(ring, 1.6), Pt(layout.Center), 7, 7);
        }
    }

    private static void Polygon(DrawingContext context, Vector2[] points, IBrush fill, Pen? pen)
    {
        var path = new StreamGeometry();
        using (var g = path.Open())
        {
            g.BeginFigure(Pt(points[0]), true);
            foreach (var point in points.Skip(1)) g.LineTo(Pt(point));
            g.EndFigure(true);
        }
        context.DrawGeometry(fill, pen, path);
    }
    private static Point Pt(Vector2 p) => new(p.X, p.Y);
    private static IBrush Brush(string hex) => new SolidColorBrush(Color.Parse(hex));
}