using System.Collections.ObjectModel;
using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

public sealed class XyrMechanismDefinition
{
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
        Inputs = new ReadOnlyDictionary<string, XylValue>(values);
    }
}