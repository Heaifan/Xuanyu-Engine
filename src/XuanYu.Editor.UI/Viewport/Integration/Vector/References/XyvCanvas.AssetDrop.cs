using Avalonia;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas
{
    private XyvNativeScene? _dropScene;
    private XyvPoint[] _dropTargets = [];
    private readonly List<Point> _dropTrail = [];
    private XyvSnapResult? _dropSnap;
    private string _dropLabel = "";
    private bool _dropInside;
    internal XyvPoint AssetDropPoint { get; private set; }

    internal void BeginAssetDrop(XyvNativeScene scene, XyvDocument document, string label)
    {
        _dropScene = scene; _dropLabel = label; _dropTrail.Clear();
        _dropTargets = SnapEnabled ? document.SnapVertices(-1, null).ToArray() : [];
    }

    internal void UpdateAssetDrop(Point position, bool allowed = true)
    {
        _dropInside = allowed && Plot.Contains(position);
        var point = DocumentAt(position);
        _dropSnap = SnapEnabled && _dropInside ? XyvSnap.Point(point, _camera.MajorGridStep/5, _camera.Scale, _dropTargets) : null;
        AssetDropPoint = _dropSnap?.Point ?? point;
        var delta = _dropTrail.Count == 0 ? default : position - _dropTrail[^1];
        if (_dropInside && (_dropTrail.Count == 0 || delta.X * delta.X + delta.Y * delta.Y >= 16))
        {
            _dropTrail.Add(position); if (_dropTrail.Count > 48) _dropTrail.RemoveAt(0);
        }
        InvalidateVisual();
    }

    public bool TryAssetDrop(Point position, out XyvPoint point)
    {
        UpdateAssetDrop(position); point = AssetDropPoint;
        return _dropInside;
    }

    internal void ClearAssetDrop()
    {
        _dropScene = null; _dropSnap = null; _dropInside = false; _dropTargets = []; _dropTrail.Clear(); InvalidateVisual();
    }

    private void DrawAssetDrop(DrawingContext context)
    {
        if (_dropScene is not { } scene || !_dropInside) return;
        var pen = new Pen(EditorTheme.Accent, 1, DashStyle.Dash);
        for (int i = 1; i < _dropTrail.Count; i++) context.DrawLine(pen, _dropTrail[i-1], _dropTrail[i]);
        var point = AssetDropPoint; var anchor = Project(point.X, point.Y);
        var box = scene.ViewBox; double scale = _camera.Scale;
        var transform = new Matrix(scale,0,0,scale,anchor.X-box.CenterX*scale,anchor.Y-box.CenterY*scale);
        using (context.PushOpacity(.55)) scene.Draw(context, transform);
        var b = scene.Bounds ?? new Rect(box.X, box.Y, box.Width, box.Height);
        var ghost = new Rect(b.X*scale+transform.M31,b.Y*scale+transform.M32,b.Width*scale,b.Height*scale);
        context.DrawRectangle(null, pen, ghost);
        context.DrawLine(pen, new Point(anchor.X-6,anchor.Y), new Point(anchor.X+6,anchor.Y));
        context.DrawLine(pen, new Point(anchor.X,anchor.Y-6), new Point(anchor.X,anchor.Y+6));
        if (_dropSnap is { } hit)
        {
            var guide = new Pen(Brushes.SeaGreen, 1);
            if (hit.XGuide is { } x) { var p=Project(x.X,x.Y); context.DrawLine(guide,new Point(p.X,Plot.Top),new Point(p.X,Plot.Bottom)); }
            if (hit.YGuide is { } y) { var p=Project(y.X,y.Y); context.DrawLine(guide,new Point(Plot.Left,p.Y),new Point(Plot.Right,p.Y)); }
            context.DrawEllipse(EditorTheme.PanelBg, guide, new Rect(anchor.X-3,anchor.Y-3,6,6));
        }
        Label(context, _dropLabel+" · 放置预览 / Esc 取消", new Point(Plot.Left+8,Plot.Bottom-20));
    }
}