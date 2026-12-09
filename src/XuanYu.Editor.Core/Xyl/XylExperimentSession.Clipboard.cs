using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public sealed class XylExperimentClipboard
{
    internal XylExperimentSessionState Snapshot { get; }
    internal Guid[] ObjectIds { get; }
    internal Guid[] ModelIds { get; }
    internal XylExperimentClipboard(XylExperimentSessionState snapshot, Guid[] objects, Guid[] models)
    { Snapshot = snapshot; ObjectIds = objects; ModelIds = models; }
}

public sealed record XylExperimentPasteResult(IReadOnlyDictionary<Guid, Guid> Objects,
    IReadOnlyDictionary<Guid, Guid> Models);

public sealed partial class XylExperimentSession
{
    private sealed record PastedObject(Guid Id, IReadOnlyDictionary<Guid, Guid> Properties);

    public XylExperimentClipboard CopyMaterials(IReadOnlyCollection<Guid> objectIds, IReadOnlyCollection<Guid> modelIds) =>
        new(State, State.Objects.Where(o => objectIds.Contains(o.Object.Id)).Select(o => o.Object.Id).ToArray(),
            State.Models.Where(m => modelIds.Contains(m.InstanceId)).Select(m => m.InstanceId).ToArray());

    public XylExperimentPasteResult PasteMaterials(XylExperimentClipboard clipboard)
    {
        var objects = State.Objects.ToList(); var models = State.Models.ToList();
        var objectMap = new Dictionary<Guid, PastedObject>(); var modelMap = new Dictionary<Guid, Guid>();
        var objectNames = objects.Select(o => o.Object.Name).ToHashSet(StringComparer.Ordinal);
        var modelNames = models.Select(m => m.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var id in clipboard.ObjectIds)
        {
            var source = clipboard.Snapshot.Objects.Single(o => o.Object.Id == id);
            var properties = source.Object.Properties.ToDictionary(p => p.Id, _ => Guid.NewGuid());
            var copy = source.Object with { Id = Guid.NewGuid(), Name = CopyName(source.Object.Name, objectNames),
                Properties = Array.AsReadOnly(source.Object.Properties.Select(p => p with { Id = properties[p.Id] }).ToArray()) };
            objects.Add(source with { Object = copy }); objectMap.Add(id, new(copy.Id, properties));
        }
        foreach (var id in clipboard.ModelIds)
        {
            var source = clipboard.Snapshot.Models.Single(m => m.InstanceId == id);
            var copy = source with { InstanceId = Guid.NewGuid(), Name = CopyName(source.Name, modelNames) };
            models.Add(copy); modelMap.Add(id, copy.InstanceId);
        }
        var result = new XylExperimentPasteResult(objectMap.ToDictionary(p => p.Key, p => p.Value.Id), modelMap);
        if (objectMap.Count == 0 && modelMap.Count == 0) return result;
        var inputs = CopyInputSettings(clipboard.Snapshot, objects, models, objectMap, modelMap);
        Commit(State with { Objects = objects.ToArray(), Models = models.ToArray(), Inputs = inputs });
        return result;
    }

    private static string CopyName(string name, HashSet<string> used)
    {
        string prefix = name + " 副本", candidate = prefix; int i = 2;
        while (!used.Add(candidate)) candidate = prefix + " " + i++;
        return candidate;
    }
}