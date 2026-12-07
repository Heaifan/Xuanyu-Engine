namespace XuanYu.Editor.Xyl;

public readonly record struct XylLinkPoint(double X, double Y);
public readonly record struct XylLinkArea(double Left, double Top, double Right, double Bottom);
public readonly record struct XylLinkEndpoints(XylLinkPoint From, XylLinkPoint To);

public static partial class XylMathLinkRouting
{
    public static XylLinkPoint[][] Arrange(IReadOnlyList<XylLinkEndpoints> links, IReadOnlyList<XylLinkArea> areas)
    {
        var routes = new XylLinkPoint[links.Count][];
        for (int i = 0; i < links.Count; i++)
        {
            var link = links[i];
            int source = Find(areas, link.From, true), target = Find(areas, link.To, false);
            routes[i] = source < 0 || target < 0 ? [] : Route(link, areas, source, target, routes.Take(i));
        }
        return routes;
    }

    private static int Find(IReadOnlyList<XylLinkArea> areas, XylLinkPoint p, bool source)
    {
        for (int i = 0; i < areas.Count; i++)
        {
            var r = areas[i];
            if (Math.Abs(p.X - (source ? r.Right - 5 : r.Left + 5)) < .1 && p.Y >= r.Top && p.Y <= r.Bottom)
                return i;
        }
        return -1;
    }

    private static XylLinkPoint[] Route(XylLinkEndpoints link, IReadOnlyList<XylLinkArea> areas,
        int source, int target, IEnumerable<XylLinkPoint[]> previous)
    {
        var a = link.From; var b = link.To;
        var used = previous.SelectMany(Segments).ToArray();
        var rows = areas.SelectMany(r => new[] { r.Top - 16, r.Bottom + 16 }).Distinct().ToArray();
        var best = Array.Empty<XylLinkPoint>(); double score = double.PositiveInfinity;
        foreach (double offset in new[] { 16d, 28d, 40d })
        {
            var start = new XylLinkPoint(areas[source].Right + offset, a.Y);
            var end = new XylLinkPoint(areas[target].Left - offset, b.Y);
            if (start.X <= end.X)
            {
                double middle = (start.X + end.X) / 2;
                foreach (double x in new[] { start.X, middle, end.X }.Distinct())
                    Consider([a, new(x, a.Y), new(x, b.Y), b]);
            }
            foreach (double y in rows)
                Consider([a, start, new(start.X, y), new(end.X, y), end, b]);
        }
        return best;

        void Consider(XylLinkPoint[] candidate)
        {
            if (!Clear(candidate, areas, source, target)) return;
            double cost = Segments(candidate).Sum(s => Length(s) + 3 * used.Sum(u => Overlap(s, u)));
            if (cost >= score) return;
            score = cost; best = candidate;
        }
    }
}