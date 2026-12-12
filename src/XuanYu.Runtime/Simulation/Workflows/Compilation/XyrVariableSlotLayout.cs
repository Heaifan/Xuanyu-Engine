using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

public sealed class XyrVariableSlotLayout
{
    private readonly Dictionary<string, int> _indices = new(StringComparer.Ordinal);
    private readonly string[] _names;

    public XyrVariableSlotLayout(IEnumerable<string> names)
    {
        var ordered = new List<string>();
        foreach (string name in names)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            if (_indices.TryAdd(name, ordered.Count))
                ordered.Add(name);
        }
        _names = ordered.ToArray();
    }

    public int Count => _names.Length;
    public int IndexOf(string name) => _indices[name];
    internal string NameOf(int index) => _names[index];

    public XyrVariableSlots Bind(IReadOnlyDictionary<string, XylValue> inputs)
    {
        var slots = new XyrVariableSlots(this);
        // 固定布局仅包含当前编译计划声明或引用的变量。
        foreach (var (name, value) in inputs)
            if (_indices.TryGetValue(name, out int index))
                slots.Write(index, value);
        return slots;
    }
    internal XyrVariableSlots BindDefinition(XyrMechanismDefinition definition)
    {
        var inputs = definition.GetInputEnumerator();
        var slots = new XyrVariableSlots(this);
        while (inputs.MoveNext())
        {
            var (name, value) = inputs.Current;
            if (_indices.TryGetValue(name, out int index))
                slots.Write(index, value);
        }
        return slots;
    }
}