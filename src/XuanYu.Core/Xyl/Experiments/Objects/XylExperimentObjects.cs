namespace XuanYu.Core.Xyl;

public sealed class XylExperimentObjects
{
    private readonly Dictionary<Guid, XylExperimentObject> _objects = new();
    public IReadOnlyCollection<XylExperimentObject> Objects => _objects.Values;

    public void Add(XylExperimentObject definition)
    {
        var snapshot = Snapshot(definition);
        if (!_objects.TryAdd(snapshot.Id, snapshot))
            throw new InvalidOperationException($"实验对象已存在：{snapshot.Id}");
    }

    public void Replace(XylExperimentObject definition)
    {
        var snapshot = Snapshot(definition);
        if (!_objects.ContainsKey(snapshot.Id))
            throw new KeyNotFoundException($"实验对象不存在：{snapshot.Id}");
        _objects[snapshot.Id] = snapshot;
    }

    public XylExperimentObject Get(Guid id) => _objects.TryGetValue(id, out var item)
        ? item : throw new KeyNotFoundException($"实验对象不存在：{id}");

    public bool Remove(Guid id) => _objects.Remove(id);

    private static XylExperimentObject Snapshot(XylExperimentObject definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ValidateIdentity(definition.Id, definition.Name);
        ArgumentNullException.ThrowIfNull(definition.Properties);
        var properties = definition.Properties.ToArray();
        ValidateProperties(properties);
        return definition with { Properties = Array.AsReadOnly(properties) };
    }

    private static void ValidateProperties(XylExperimentProperty[] properties)
    {
        var ids = new HashSet<Guid>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in properties)
        {
            ArgumentNullException.ThrowIfNull(property);
            ValidateIdentity(property.Id, property.Name);
            if (!ids.Add(property.Id))
                throw new ArgumentException($"重复的实验属性标识：{property.Id}");
            if (!names.Add(property.Name))
                throw new ArgumentException($"重复的实验属性名称：{property.Name}");
        }
    }

    private static void ValidateIdentity(Guid id, string name)
    {
        if (id == Guid.Empty) throw new ArgumentException("实验标识不能为空。");
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("实验名称不能为空。");
    }
}