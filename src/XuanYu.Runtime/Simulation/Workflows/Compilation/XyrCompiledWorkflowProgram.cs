using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

public sealed class XyrCompiledWorkflowProgram
{
    private readonly XyrVariableSlotLayout _layout;
    private readonly Action<XyrVariableSlots, Dictionary<string, XylValue>> _run;
    private readonly XyrWorkflowProgram _interpreted;

    internal XyrCompiledWorkflowProgram(XyrVariableSlotLayout layout,
        Action<XyrVariableSlots, Dictionary<string, XylValue>> run,
        XyrWorkflowProgram interpreted)
    {
        _layout = layout;
        _run = run;
        _interpreted = interpreted;
    }

    public XyrMechanismResult Execute(XyrMechanismContext context)
    {
        var slots = _layout.Bind(context.Inputs);
        var outputs = new Dictionary<string, XylValue>(StringComparer.Ordinal);
        _run(slots, outputs);
        return new XyrMechanismResult(outputs);
    }

    public XyrMechanismResult ExecuteTraced(XyrMechanismContext context, XyrWorkflowTrace trace) =>
        _interpreted.ExecuteTraced(context, trace);
}