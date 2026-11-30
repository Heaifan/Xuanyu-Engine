using XuanYu.World.Ecs;

namespace XuanYu.World.Zoc;

public static class ZocSceneReader
{
    public static ZocRegion BuildLocal(WorldScene scene, Guid root,
        IReadOnlySet<Guid> participants, ZocProfile profile)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(participants);
        if (scene.Find(root) is null)
            throw new KeyNotFoundException("区域所属组织不存在。");
        var points = ReadLocal(scene, root, participants);
        return ZocBuilder.Build(points, profile);
    }

    private static List<ZocPoint> ReadLocal(WorldScene scene, Guid root,
        IReadOnlySet<Guid> participants)
    {
        var points = new List<ZocPoint>();
        var pending = new Stack<Guid>();
        pending.Push(root);
        while (pending.TryPop(out Guid id))
        {
            if (participants.Contains(id))
            {
                var p = scene.GetSpatialPosition(id);
                if (p.Space != SpatialSpace.Local)
                    throw new InvalidOperationException("本地几何内核不能直接读取 ECEF 坐标。");
                points.Add(new(p.X, p.Y));
            }
            foreach (Guid child in scene.GetOrganizationChildren(id)) pending.Push(child);
        }
        return points;
    }
}