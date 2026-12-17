namespace XuanYu.Runtime;

public sealed class XyrWorkflowProgram
{
    private readonly Action<XyrWorkflowFrame> _run;

    private readonly int _localCapacity;
    internal IReadOnlyDictionary<Guid, XyrWorkflowInstruction> PreparedInstructions { get; }

    internal XyrWorkflowProgram(Action<XyrWorkflowFrame> run, int localCapacity,
        IReadOnlyDictionary<Guid, XyrWorkflowInstruction> prepared)
    {
        _run = run;
        _localCapacity = localCapacity;
        PreparedInstructions = prepared;
    }

    public XyrMechanismResult Execute(XyrMechanismContext context) => ExecuteCore(context, null);

    public XyrMechanismResult ExecuteTraced(XyrMechanismContext context, XyrWorkflowTrace trace) =>
        ExecuteCore(context, trace);

    private XyrMechanismResult ExecuteCore(XyrMechanismContext context, XyrWorkflowTrace? trace)
    {
        var frame = new XyrWorkflowFrame(context, trace, _localCapacity);
        _run(frame);
        return frame.Result();
    }
}