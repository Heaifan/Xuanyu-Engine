using Avalonia;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvNativeScene
{
    public void DrawLayerFocus(DrawingContext c, Matrix matrix, IReadOnlyList<int> indices, double outside)
    {
        var entries = indices.Where(i => i >= 0 && i < _layers.Count).Select(i => _layers[i]).ToArray();
        if (entries.Length == 0) { Draw(c, matrix); return; }
        HashSet<XyvNativeNode> keep = [];
        foreach (var e in entries) { keep.UnionWith(e.Path); e.Node.IncludeSubtree(keep); }
        using var view = c.PushTransform(matrix);
        _root.Draw(c, keep: keep, outside: outside);
        foreach (var e in entries.Where(e => !Visible(e) || !e.Node.HasThumbnailPaint))
            if (e.Node.GeometryBounds is { } b)
                c.DrawRectangle(null, new Pen(EditorTheme.Accent, 1.5 / Math.Max(.000001, Math.Abs(matrix.M11)), DashStyle.Dash), XyvNativeNode.Map(b, e.World));
    }
    public void DrawThumbnail(DrawingContext c, Matrix matrix, int index)
    {
        if (index < 0 || Visible(_layers[index]) && _layers[index].Node.HasThumbnailPaint) { Draw(c, matrix, index); return; }
        var entry = _layers[index];
        using var view = c.PushTransform(matrix);
        using var root = c.PushTransform(XyvNativeNode.AvaloniaMatrix(_root.Matrix));
        DrawOutlinePath(c, entry.Path, 0, new Pen(EditorTheme.TextSub, 1.4 / Math.Max(.000001, Math.Abs(matrix.M11))));
    }
    private static void DrawOutlinePath(DrawingContext c, XyvNativeNode[] path, int i, IPen pen)
    {
        if (i == path.Length - 1) { path[i].DrawOutline(c, pen); return; }
        using var transform = c.PushTransform(XyvNativeNode.AvaloniaMatrix(path[i].Matrix));
        DrawOutlinePath(c, path, i + 1, pen);
    }
}