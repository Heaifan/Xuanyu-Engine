using XuanYu.World;
using XuanYu.World.Zoc;

namespace XuanYu.Editor.Pages;

internal readonly record struct ZocViewSample(Guid Id, ZocPoint Point);

internal sealed class ZocViewParticipants
{
    private HashSet<Guid> _first = [], _second = [];

    public void Bind(WorldScene world, bool second, Guid? root)
    {
        var leaves = new HashSet<Guid>();
        foreach (Guid id in Descendants(world, root))
            if (world.GetOrganizationChildren(id).Count == 0) leaves.Add(id);
        if (second) _second = leaves;
        else _first = leaves;
    }

    public ZocViewSample[] Read(WorldScene world, Guid? root, GeoZocFrame frame, ref int excluded)
    {
        var result = new List<ZocViewSample>();
        foreach (Guid id in Descendants(world, root))
        {
            if (!_first.Contains(id) && !_second.Contains(id)) continue;
            if (!frame.TryProject(world.GetSpatialPosition(id), out var point)) { excluded++; continue; }
            result.Add(new(id, point));
        }
        return result.OrderBy(x => x.Id).ToArray();
    }

    private static IEnumerable<Guid> Descendants(WorldScene world, Guid? root)
    {
        if (root is not Guid id || world.Find(id) is null) yield break;
        var pending = new Stack<Guid>();
        pending.Push(id);
        while (pending.TryPop(out var current))
        {
            yield return current;
            foreach (Guid child in world.GetOrganizationChildren(current)) pending.Push(child);
        }
    }
}