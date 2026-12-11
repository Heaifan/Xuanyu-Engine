using System.Diagnostics;

namespace XuanYu.Runtime;

// 调试器只在显式诊断运行时接入。
public sealed class XyrWorkflowTrace
{
    private readonly List<XyrWorkflowTraceEntry> _entries = [];
    private readonly XyrWorkflowDebugger? _debugger;
    public IReadOnlyList<XyrWorkflowTraceEntry> Entries { get; }
    private XyrWorkflowTraceEntry? _current;

    public XyrWorkflowTrace() : this(null) { }
    public XyrWorkflowTrace(XyrWorkflowDebugger? debugger)
    { _debugger = debugger; Entries = _entries.AsReadOnly(); }

    public IReadOnlyList<XyrWorkflowTraceEntry> Snapshot() => _entries.Select(e => e.Copy()).ToArray();

    internal void Execute(Guid id, XyrWorkflowInstruction instruction,
        XyrWorkflowArguments args, XyrWorkflowFrame frame)
    {
        var parent = _current;
        var entry = new XyrWorkflowTraceEntry(_entries.Count + 1, id, instruction,
            frame, parent is null ? 0 : parent.Depth + 1);
        _entries.Add(entry); _current = entry;
        long? start = null;
        try
        {
            _debugger?.BeforeInstruction(this, entry);
            entry.Status = XyrWorkflowTraceStatus.Running;
            start = Stopwatch.GetTimestamp();
            instruction.Execute(frame, args);
            entry.Status = XyrWorkflowTraceStatus.Completed;
        }
        catch (OperationCanceledException) when (_debugger?.IsCancellationRequested == true)
        { entry.Status = XyrWorkflowTraceStatus.Stopped; throw; }
        catch (Exception error)
        { entry.Status = XyrWorkflowTraceStatus.Faulted; entry.Error = error.Message; throw; }
        finally
        {
            _current = parent;
            entry.Complete(frame, start is long time ? Stopwatch.GetElapsedTime(time) : TimeSpan.Zero);
        }
    }

    internal void RecordBranch(string branch) => _current!.RecordBranch(branch);
}