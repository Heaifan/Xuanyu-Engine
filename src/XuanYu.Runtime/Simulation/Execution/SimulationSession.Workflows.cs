namespace XuanYu.Runtime;

public enum XyrWorkflowExecutionMode
{
    Interpreted,
    Traced,
    Compiled
}

public sealed partial class SimulationSession
{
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
}