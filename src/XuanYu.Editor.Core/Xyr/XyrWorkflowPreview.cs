using XuanYu.Runtime;
using XuanYu.World;

namespace XuanYu.Editor.Xyr;

public static class XyrWorkflowPreview
{
    public static XyrMechanismExecution Run(XyrWorkflowDraft draft, XyrWorkflowRegistry registry) =>
        Run(draft, registry, null);

    public static XyrMechanismExecution Run(XyrWorkflowDraft draft, XyrWorkflowRegistry registry,
        XyrWorkflowTrace? trace) => Run(draft, registry, trace, null);

    public static XyrMechanismExecution Run(XyrWorkflowDraft draft, XyrWorkflowRegistry registry,
        XyrWorkflowTrace? trace, Action<XyrWorkflowExecutionMode>? prepared)
    {
        var session = new SimulationSession(new WorldScene());
        XyrMechanismExecution result = default;
        session.MechanismExecuted += execution => result = execution;
        var mode = session.RegisterWorkflow(new XyrMechanismDefinition("工作流试运行"),
            1, 0, draft.Steps, registry, trace);
        prepared?.Invoke(mode);
        session.Start(42);
        try
        {
            session.Step();
            return result;
        }
        finally { session.Stop(); }
    }
}