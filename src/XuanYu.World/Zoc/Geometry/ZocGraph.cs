namespace XuanYu.World.Zoc;

internal sealed class ZocGraph
{
    private readonly int[] _roots;
    public HashSet<int>[] Links { get; }
    public int ComponentCount { get; private set; }

    public ZocGraph(IReadOnlyList<ZocPoint> points, double limit)
    {
        _roots = Enumerable.Range(0, points.Count).ToArray();
        Links = _roots.Select(_ => new HashSet<int>()).ToArray();
        ComponentCount = points.Count;
        double limitSquared = limit * limit;
        for (int i = 0; i < points.Count; i++)
            for (int j = 0; j < i; j++)
            {
                double dx = points[i].X - points[j].X;
                double dy = points[i].Y - points[j].Y;
                if (dx * dx + dy * dy >= limitSquared) continue;
                Links[i].Add(j);
                int a = Root(i), b = Root(j);
                if (a == b) continue;
                _roots[a] = b;
                ComponentCount--;
            }
    }

    private int Root(int i)
    {
        while (_roots[i] != i)
        {
            _roots[i] = _roots[_roots[i]];
            i = _roots[i];
        }
        return i;
    }
}