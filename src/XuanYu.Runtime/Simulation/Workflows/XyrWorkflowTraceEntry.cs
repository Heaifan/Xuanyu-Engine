using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

public enum XyrWorkflowTraceStatus { Waiting, Running, Completed, Faulted, Stopped }

public sealed class XyrWorkflowTraceEntry
{
    public int Sequence { get; }
    public Guid StepId { get; }
    public string InstructionId { get; }
    public string DisplayName { get; }
    public long Tick { get; }
    public int Depth { get; }
    public IReadOnlyDictionary<string, XylValue> VariablesBefore { get; }
    public IReadOnlyDictionary<string, XylValue> OutputsBefore { get; }
    public IReadOnlyDictionary<string, XylValue> VariablesAfter { get; private set; }
    public IReadOnlyDictionary<string, XylValue> OutputsAfter { get; private set; }
    public IReadOnlyList<string> Branches { get; private set; }
    public XyrWorkflowTraceStatus Status { get; internal set; }
    public TimeSpan Elapsed { get; private set; }
    public string? Error { get; internal set; }
    private List<string> _branches = [];

    internal XyrWorkflowTraceEntry(int sequence, Guid stepId, XyrWorkflowInstruction instruction,
        XyrWorkflowFrame frame, int depth)
    {
        Sequence = sequence; StepId = stepId; InstructionId = instruction.Id;
        DisplayName = instruction.DisplayName; Tick = frame.Context.Tick; Depth = depth;
        VariablesBefore = VariablesAfter = frame.VariableSnapshot;
        OutputsBefore = OutputsAfter = frame.OutputSnapshot;
        Branches = _branches.AsReadOnly();
    }

    internal XyrWorkflowTraceEntry Copy()
    {
        var copy = (XyrWorkflowTraceEntry)MemberwiseClone();
        copy._branches = new(_branches); copy.Branches = copy._branches.AsReadOnly();
        return copy;
    }

    internal void RecordBranch(string branch) => _branches.Add(branch);

    internal void Complete(XyrWorkflowFrame frame, TimeSpan elapsed)
    {
        VariablesAfter = frame.VariableSnapshot;
        OutputsAfter = frame.OutputSnapshot;
        Elapsed = elapsed;
    }

}