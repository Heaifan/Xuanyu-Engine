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
            return XyrWorkflowExecutionMode.Traced;
        }
        if (!registry.HasDefaultInstructions || !SupportsCompilation(steps))
        {
            RegisterMechanism(definition, periodTicks, order, interpreted.Execute);
            return XyrWorkflowExecutionMode.Interpreted;
        }
        var compiled = XyrCompiledWorkflowCompiler.CompileValidated(steps, interpreted, true);
        RegisterMechanism(definition, periodTicks, order, compiled.Execute);
        return XyrWorkflowExecutionMode.Compiled;
    }

    private static bool SupportsCompilation(IReadOnlyList<XyrWorkflowStep> steps)
    {
        foreach (var step in steps)
        {
            if (step.InstructionId is not ("set" or "if" or "output")) return false;
            if (step.Then is { } yes && !SupportsCompilation(yes)) return false;
            if (step.Else is { } no && !SupportsCompilation(no)) return false;
        }
        return true;
    }
}