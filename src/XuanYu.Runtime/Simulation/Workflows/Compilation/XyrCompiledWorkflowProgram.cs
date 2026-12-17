using XuanYu.Core.Xyl;
using XuanYu.World;

namespace XuanYu.Runtime;

public sealed class XyrCompiledWorkflowProgram
{
    private readonly XyrVariableSlotLayout _layout;
    private readonly Action<XyrVariableSlots, Dictionary<string, XylValue>, WorldScene> _run;
    private readonly XyrWorkflowProgram _interpreted;
    private readonly int? _outputCapacity;

    internal XyrCompiledWorkflowProgram(XyrVariableSlotLayout layout,
        Action<XyrVariableSlots, Dictionary<string, XylValue>, WorldScene> run,
        XyrWorkflowProgram interpreted, int? outputCapacity)
    {
        _layout = layout;
        _run = run;
        _interpreted = interpreted;
        _outputCapacity = outputCapacity;
    }

    public XyrMechanismResult Execute(XyrMechanismContext context)
    {
        var slots = _layout.BindDefinition(context.Definition);
        bool hasExactCapacity = _outputCapacity is int;
        var outputs = new Dictionary<string, XylValue>(_outputCapacity ?? 0, StringComparer.Ordinal);
        _run(slots, outputs, context.World);
        // 无法证明固定输出键集合时，保留原有按实际输出数量快照的行为。
        return hasExactCapacity ? XyrMechanismResult.TakeOwnedOutputs(outputs) : new XyrMechanismResult(outputs);
    }

    public XyrMechanismResult ExecuteTraced(XyrMechanismContext context, XyrWorkflowTrace trace) =>
        _interpreted.ExecuteTraced(context, trace);
}