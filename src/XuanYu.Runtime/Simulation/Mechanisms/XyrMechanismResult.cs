using System.Collections.ObjectModel;
using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

public sealed class XyrMechanismResult
{
    public static XyrMechanismResult Empty { get; } = new(new Dictionary<string, XylValue>());
    public IReadOnlyDictionary<string, XylValue> Outputs { get; }

    public XyrMechanismResult(IReadOnlyDictionary<string, XylValue> outputs)
    {
        Outputs = new ReadOnlyDictionary<string, XylValue>(
            new Dictionary<string, XylValue>(outputs, StringComparer.Ordinal));
    }
}

public readonly record struct XyrMechanismExecution(
    string MechanismId, long Tick, XyrMechanismResult Result);