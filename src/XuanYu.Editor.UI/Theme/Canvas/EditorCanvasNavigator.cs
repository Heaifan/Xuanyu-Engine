using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed class EditorCanvasNavigator : Control
{
    private readonly EditorCanvas2D _canvas;
    private Rect _map;
    private double _scale = 1;
    private Point _origin;
    private Vector _offset;
    private IPointer? _drag;
    private static readonly IPen Outline = new Pen(EditorTheme.Accent, 1.8);
    private static readonly IPen SelectedLink = new Pen(EditorTheme.Accent, 1.5);
    private static readonly IPen Link = new Pen(EditorTheme.TextSub, .7);
    public EditorCanvasNavigator(EditorCanvas2D canvas)
    {
        _canvas = canvas; Height = 112; Width = 184; ClipToBounds = true;
        canvas.ViewChanged += InvalidateVisual;
        PointerCaptureLost += (_, _) => { _drag = null; InvalidateVisual(); };
    }
    private void UpdateMap()
    {
        if (_drag is not null) return;
        var extent = _canvas.ContentExtent.Union(_canvas.VisibleArea);
        _map = new Rect(extent.X - 16, extent.Y - 16, extent.Width + 32, extent.Height + 32);
        _scale = Math.Max(.000001, Math.Min((Bounds.Width - 8) / _map.Width, (Bounds.Height - 8) / _map.Height));
        _origin = new Point((Bounds.Width - _map.Width * _scale) / 2, (Bounds.Height - _map.Height * _scale) / 2);
    }
    private Point Project(Point p) => new(_origin.X + (p.X - _map.X) * _scale, _origin.Y + (p.Y - _map.Y) * _scale);
    private Rect Project(Rect r) => new(Project(r.TopLeft), Project(r.BottomRight));
    private Point Unproject(Point p) => new(_map.X + (p.X - _origin.X) / _scale, _map.Y + (p.Y - _origin.Y) / _scale);
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Bounds.Width <= 8 || Bounds.Height <= 8) return;
        UpdateMap();
        context.FillRectangle(EditorTheme.PanelHeaderBg, new Rect(Bounds.Size));
        using var clip = context.PushClip(new Rect(Bounds.Size));
        context.DrawRectangle(EditorTheme.AccentSoft, null, Project(_canvas.VisibleArea));
        for (int i = 0; i < _canvas.Connections.Count; i++)
        {
            var (a, b) = _canvas.Connections[i];
            var pen = i == _canvas.SelectedConnection ? SelectedLink : Link;
            var route = _canvas.ConnectionRoute(i);
            if (route.Count > 1)
                for (int j = 1; j < route.Count; j++) context.DrawLine(pen, Project(route[j - 1]), Project(route[j]));
            else context.DrawLine(pen, Project(a), Project(b));
        }
        foreach (var area in _canvas.ItemAreas) context.DrawRectangle(EditorTheme.TextSub, null, Project(area));
        context.DrawRectangle(null, Outline, Project(_canvas.VisibleArea));
    }
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        UpdateMap(); var point = Unproject(e.GetPosition(this));
        var visible = _canvas.VisibleArea;
        _offset = visible.Contains(point) ? visible.Center - point : new Vector(0, 0);
        _drag = e.Pointer; e.Pointer.Capture(this); _canvas.CenterOn(point + _offset); e.Handled = true;
    }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_drag != e.Pointer) return;
        _canvas.CenterOn(Unproject(e.GetPosition(this)) + _offset); e.Handled = true;
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_drag != e.Pointer || e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _drag = null; e.Pointer.Capture(null); InvalidateVisual(); e.Handled = true;
    }
}