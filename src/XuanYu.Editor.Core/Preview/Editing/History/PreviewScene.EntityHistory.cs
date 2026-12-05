namespace XuanYu.Editor.Preview;

public sealed partial class PreviewScene
{
    public bool CanCopyEntity(Guid id, bool recursive = false)
    {
        var ids = EntityEditScope(id, recursive);
        return ids.Length > 0 && !ids.Any(x => x == LocalTerrainId);
    }

    public Guid? CopyEntity(Guid id, bool recursive = false)
    {
        if (_transformEdit is not null || !CanCopyEntity(id, recursive)) return null;
        var source = CaptureEntityEdits(EntityEditScope(id, recursive));
        var map = source.ToDictionary(s => s.Id, _ => Guid.NewGuid());
        var names = World.Entities.Select(e => e.Name).ToHashSet(StringComparer.Ordinal);
        var copies = source.Select(s => s with
        {
            Id = map[s.Id], Name = CopyName(s.Name, names),
            Parent = s.Parent is Guid parent && map.TryGetValue(parent, out Guid copy) ? copy : s.Parent,
            Children = s.Children.Where(map.ContainsKey).Select(child => map[child]).ToArray()
        }).ToArray();
        Guid? before = SelectedId;
        Guid after = map[id];
        RestoreEntityEdits(copies, after);
        RecordEdit(() => RemoveEntityEdits(copies, before), () => RestoreEntityEdits(copies, after));
        Publish();
        return after;
    }

    public bool DeleteEntityGroup(Guid id) => DeleteEntityEdits(id, true);

    private bool DeleteEntityEdits(Guid id, bool recursive)
    {
        if (_transformEdit is not null || !CanCopyEntity(id, recursive)) return false;
        var snapshots = CaptureEntityEdits(EntityEditScope(id, recursive));
        Guid? before = SelectedId;
        Guid? after = snapshots.Any(s => s.Id == before) ? null : before;
        RemoveEntityEdits(snapshots, after);
        RecordEdit(() => RestoreEntityEdits(snapshots, before), () => RemoveEntityEdits(snapshots, after));
        Publish();
        return true;
    }

    private static string CopyName(string name, HashSet<string> names)
    {
        for (int i = 2; ; i++)
        {
            string candidate = $"{name}_{i:000}";
            if (names.Add(candidate)) return candidate;
        }
    }
}