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
        XyrWorkflowTrace? trace, Action<XyrWorkflowExecutionMode>? prepared) =>
        Run(draft, registry, trace, prepared, null);

    public static XyrMechanismExecution Run(XyrWorkflowDraft draft, XyrWorkflowRegistry registry,
        XyrWorkflowTrace? trace, Action<XyrWorkflowExecutionMode>? prepared, Action<string>? display,
        WorldScene? world = null) => Prepare(draft, registry, trace, prepared, display, world)();

    public static Func<XyrMechanismExecution> Prepare(XyrWorkflowDraft draft, XyrWorkflowRegistry registry,
        XyrWorkflowTrace? trace, Action<XyrWorkflowExecutionMode>? prepared, Action<string>? display, WorldScene? world)
    {
        bool fields = XyrXysFieldInstructions.UsesFields(draft.Steps);
        var session = new SimulationSession(fields ? world ?? throw new InvalidOperationException("字段试运行需要项目场景。") : new WorldScene());
        XyrMechanismExecution result = default;
        session.MechanismExecuted += execution => result = execution;
        var mode = session.RegisterWorkflow(new XyrMechanismDefinition("工作流试运行"),
            1, 0, draft.Steps, registry, trace);
        prepared?.Invoke(mode);
        display?.Invoke("执行模式：" + (mode switch
        {
            XyrWorkflowExecutionMode.Compiled => "分段编译",
            XyrWorkflowExecutionMode.Traced => "追踪解释（Trace）",
            XyrWorkflowExecutionMode.Interpreted => "解释执行 · " + session.LastWorkflowFallbackReason,
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        }));
        session.Start(42);
        return () =>
        {
            try { session.Step(); return result; }
            finally { session.Stop(); }
        };
    }
}