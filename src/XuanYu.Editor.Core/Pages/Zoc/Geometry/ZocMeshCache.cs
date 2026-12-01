using System.Numerics;
using XuanYu.Render;
using XuanYu.World.Zoc;

namespace XuanYu.Editor.Pages;

internal sealed class ZocMeshCache
{
    private ZocViewSnapshot? _snapshot;
    private object? _surface;
    private ZocViewStyle _style;
    private int _selection;
    private RenderMesh? _mesh;
    public ZocPoint Pivot { get; private set; }

    public RenderMesh? Read(ZocViewSnapshot snapshot, object? surface, ZocViewStyle style,
        int selection, Func<double, double, ZocPoint, Vector3?> project)
    {
        if (ReferenceEquals(_snapshot, snapshot) && Equals(_surface, surface) &&
            _style == style && _selection == selection) return _mesh;
        _snapshot = snapshot; _surface = surface; _style = style; _selection = selection;
        var cells = snapshot.First.Mask.Cells.Concat(snapshot.Second.Mask.Cells);
        if (!cells.Any()) { Pivot = default; return _mesh = null; }
        double step = snapshot.First.Mask.CellSize;
        Pivot = new(cells.Min(c => c.X) * step, cells.Min(c => c.Y) * step);
        return _mesh = ZocSurfaceMesh.Build(snapshot.Comparison, style, selection,
            (x, y) => project(x, y, Pivot));
    }
}