namespace XuanYu.Runtime;

public enum XyrWorkflowDebugCommand { Step, Continue }

public sealed class XyrWorkflowDebugger
{
    private readonly HashSet<Guid> _breakpoints;
    private readonly Func<XyrWorkflowTrace, XyrWorkflowTraceEntry, XyrWorkflowDebugCommand> _pause;
    private readonly CancellationToken _stop;
    private bool _step = true;

    public XyrWorkflowDebugger(IEnumerable<Guid> breakpoints,
        Func<XyrWorkflowTrace, XyrWorkflowTraceEntry, XyrWorkflowDebugCommand> pause,
        CancellationToken stop = default)
    {
        _breakpoints = new(breakpoints); _pause = pause; _stop = stop;
    }

    internal bool IsCancellationRequested => _stop.IsCancellationRequested;

    internal void BeforeInstruction(XyrWorkflowTrace trace, XyrWorkflowTraceEntry entry)
    {
        _stop.ThrowIfCancellationRequested();
        if (_step || _breakpoints.Contains(entry.StepId))
            _step = _pause(trace, entry) == XyrWorkflowDebugCommand.Step;
        _stop.ThrowIfCancellationRequested();
    }
}