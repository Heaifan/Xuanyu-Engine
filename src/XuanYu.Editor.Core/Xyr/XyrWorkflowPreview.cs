using XuanYu.Runtime;
using XuanYu.World;

namespace XuanYu.Editor.Xyr;

public static class XyrWorkflowPreview
{
    public static XyrMechanismExecution Run(XyrWorkflowDraft draft, XyrWorkflowRegistry registry) =>
        Run(draft, registry, null);

    public static XyrMechanismExecution Run(XyrWorkflowDraft draft, XyrWorkflowRegistry registry,
        XyrWorkflowTrace? trace)
    {
        var program = XyrWorkflowCompiler.Compile(draft.Steps, registry);
        var session = new SimulationSession(new WorldScene());
        XyrMechanismExecution result = default;
        session.MechanismExecuted += execution => result = execution;
        Func<XyrMechanismContext, XyrMechanismResult> execute = trace is null
            ? program.Execute : context => program.ExecuteTraced(context, trace);
        session.RegisterMechanism(new XyrMechanismDefinition("工作流试运行"), 1, 0, execute);
        session.Start(42);
        try
        {
            session.Step();
            return result;
        }
        finally { session.Stop(); }
    }
}