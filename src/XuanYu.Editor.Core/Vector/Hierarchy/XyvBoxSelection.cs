namespace XuanYu.Editor.Xyv;

public static class XyvBoxSelection
{
    public static int[] Pick(XyvDocument document, IXyvVisual? visual,
        XyvPoint start, XyvPoint end, IReadOnlyList<int> isolated)
    {
        double left = Math.Min(start.X, end.X), right = Math.Max(start.X, end.X);
        double top = Math.Min(start.Y, end.Y), bottom = Math.Max(start.Y, end.Y);
        bool contained = end.X >= start.X;
        var tree = document.Tree;
        var groups = tree.Where(t => t.Parent >= 0).Select(t => t.Parent).ToHashSet();
        var allowed = isolated.ToHashSet();
        bool InScope(int i)
        {
            if (allowed.Count == 0) return true;
            for (; i >= 0; i = tree[i].Parent) if (allowed.Contains(i)) return true;
            return false;
        }
        bool Hit(XyvBounds b) => contained
            ? b.Left >= left && b.Right <= right && b.Top >= top && b.Bottom <= bottom
            : b.Left <= right && b.Right >= left && b.Top <= bottom && b.Bottom >= top;
        return tree.Where(t => !groups.Contains(t.Index) && InScope(t.Index) && t.Visible)
            .Where(t => (visual is null ? document.LayerBounds(t.Index) : visual.LayerBounds(t.Index)) is { } b && Hit(b))
            .Select(t => t.Index).ToArray();
    }
}