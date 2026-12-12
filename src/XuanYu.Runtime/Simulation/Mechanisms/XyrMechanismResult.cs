using System.Collections.ObjectModel;
using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

public sealed class XyrMechanismResult
{
    public static XyrMechanismResult Empty { get; } = new(new Dictionary<string, XylValue>());
    public IReadOnlyDictionary<string, XylValue> Outputs { get; }

    public XyrMechanismResult(IReadOnlyDictionary<string, XylValue> outputs)
        : this(new ReadOnlyDictionary<string, XylValue>(
            new Dictionary<string, XylValue>(outputs, StringComparer.Ordinal))) { }

    private XyrMechanismResult(ReadOnlyDictionary<string, XylValue> snapshot) => Outputs = snapshot;

    // 只接收本次执行中创建、调用方不再写入的字典。
    internal static XyrMechanismResult TakeOwnedOutputs(Dictionary<string, XylValue> outputs) =>
        new(new ReadOnlyDictionary<string, XylValue>(outputs));
}

public readonly record struct XyrMechanismExecution(
    string MechanismId, long Tick, XyrMechanismResult Result);