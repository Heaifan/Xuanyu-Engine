using System.Collections.ObjectModel;
using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

public sealed class XyrMechanismDefinition
{
    private readonly Dictionary<string, XylValue> _inputs;
    public string Id { get; }
    public IReadOnlyDictionary<string, XylValue> Inputs { get; }

    public XyrMechanismDefinition(string id, IReadOnlyDictionary<string, XylValue>? inputs = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
        var values = new Dictionary<string, XylValue>(StringComparer.Ordinal);
        if (inputs is not null)
        {
            foreach (var (name, value) in inputs)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(name);
                values.Add(name, value);
            }
        }
        _inputs = values;
        Inputs = new ReadOnlyDictionary<string, XylValue>(_inputs);
    }
    // 仅内部编译路径使用；定义的输入副本构造后不再写入。
    internal Dictionary<string, XylValue>.Enumerator GetInputEnumerator() => _inputs.GetEnumerator();
}