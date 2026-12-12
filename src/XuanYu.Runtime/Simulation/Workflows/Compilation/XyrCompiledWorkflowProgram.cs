using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

public sealed class XyrCompiledWorkflowProgram
{
    private readonly XyrVariableSlotLayout _layout;
    private readonly Action<XyrVariableSlots, Dictionary<string, XylValue>> _run;
    private readonly XyrWorkflowProgram _interpreted;
    private readonly int? _outputCapacity;
    private readonly int _initialOutputCapacity;

    internal XyrCompiledWorkflowProgram(XyrVariableSlotLayout layout,
        Action<XyrVariableSlots, Dictionary<string, XylValue>> run,
        XyrWorkflowProgram interpreted, int? outputCapacity, int initialOutputCapacity)
    {
        _layout = layout;
        _run = run;
        _interpreted = interpreted;
        _outputCapacity = outputCapacity;
        _initialOutputCapacity = initialOutputCapacity;
    }

    public XyrMechanismResult Execute(XyrMechanismContext context)
    {
        var slots = _layout.BindDefinition(context.Definition);
        bool hasExactCapacity = _outputCapacity is int;
        var outputs = new Dictionary<string, XylValue>(_initialOutputCapacity, StringComparer.Ordinal);
        _run(slots, outputs);
        // 无法证明固定输出键集合时，保留原有按实际输出数量快照的行为。
        return hasExactCapacity ? XyrMechanismResult.TakeOwnedOutputs(outputs) : new XyrMechanismResult(outputs);
    }

    public XyrMechanismResult ExecuteTraced(XyrMechanismContext context, XyrWorkflowTrace trace) =>
        _interpreted.ExecuteTraced(context, trace);
}