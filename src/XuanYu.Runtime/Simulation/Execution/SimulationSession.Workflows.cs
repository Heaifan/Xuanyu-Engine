namespace XuanYu.Runtime;

public enum XyrWorkflowExecutionMode
{
    Interpreted,
    Traced,
    Compiled
}

public sealed partial class SimulationSession
{
    private readonly List<string> _runWorkflowIds = [];
    private readonly List<string> _runEventWorkflowIds = [];

    public bool IsRunWorkflowRegistered(string id) =>
        _runWorkflowIds.Contains(id) || _runEventWorkflowIds.Contains(id);

    public void RegisterRunWorkflow(XyrMechanismDefinition definition,
        IReadOnlyList<XyrWorkflowStep> steps, XyrWorkflowRegistry registry)
    {
        var trigger = XyrPeriodicTrigger.Read(steps);
        if (trigger is null)
        {
            if (XyrEventTrigger.Read(steps) is null) return;
            RegisterEventWorkflow(definition, steps, registry);
            _runEventWorkflowIds.Add(definition.Id);
            return;
        }
        RegisterWorkflow(definition, trigger.PeriodTicks, trigger.Order, steps, registry);
        _runWorkflowIds.Add(definition.Id);
    }

    public void ClearRunWorkflows()
    {
        if (IsRunning) throw new InvalidOperationException("请先停止模拟。");
        foreach (string id in _runWorkflowIds) _scheduler.Remove(id);
        foreach (string id in _runEventWorkflowIds)
        {
            _eventMechanisms.RemoveAll(entry => entry.Id == id);
            _eventMechanismIds.Remove(id);
        }
        _runWorkflowIds.Clear();
        _runEventWorkflowIds.Clear();
    }

    public XyrWorkflowExecutionMode RegisterWorkflow(XyrMechanismDefinition definition,
        int periodTicks, int order, IReadOnlyList<XyrWorkflowStep> steps,
        XyrWorkflowRegistry registry, XyrWorkflowTrace? trace = null)
    {
        var interpreted = XyrWorkflowCompiler.Compile(steps, registry);
        if (trace is not null)
        {
            RegisterMechanism(definition, periodTicks, order, context => interpreted.ExecuteTraced(context, trace));
            LastWorkflowFallbackReason = null;
            return XyrWorkflowExecutionMode.Traced;
        }
        var compiled = XyrCompiledWorkflowCompiler.TryCompileValidated(steps, interpreted, registry, true, out var fallback);
        if (compiled is null)
        {
            LastWorkflowFallbackReason = fallback;
            RegisterMechanism(definition, periodTicks, order, interpreted.Execute);
            return XyrWorkflowExecutionMode.Interpreted;
        }
        LastWorkflowFallbackReason = null;
        RegisterMechanism(definition, periodTicks, order, compiled.Execute);
        return XyrWorkflowExecutionMode.Compiled;
    }

    public string? LastWorkflowFallbackReason { get; private set; }

    public XyrWorkflowExecutionMode RegisterEventWorkflow(XyrMechanismDefinition definition,
        IReadOnlyList<XyrWorkflowStep> steps,
        XyrWorkflowRegistry registry, XyrWorkflowTrace? trace = null)
    {
        var interpreted = XyrWorkflowCompiler.Compile(steps, registry);
        var trigger = XyrEventTrigger.Read(steps) ?? throw new ArgumentException("事件工作流缺少事件触发声明。");
        string? fallback = null;
        var compiled = trace is null ? XyrCompiledWorkflowCompiler.TryCompileValidated(
            steps, interpreted, registry, true, out fallback) : null;
        LastWorkflowFallbackReason = fallback;
        RegisterFilteredEventMechanism<XyrWorkflowEvent>(definition, (context, _) =>
            trace is not null ? interpreted.ExecuteTraced(context, trace) :
            compiled is not null ? compiled.Execute(context) : interpreted.Execute(context),
            value => value.Data.EventType == trigger.EventType);
        return trace is not null ? XyrWorkflowExecutionMode.Traced :
            compiled is not null ? XyrWorkflowExecutionMode.Compiled : XyrWorkflowExecutionMode.Interpreted;
    }
}