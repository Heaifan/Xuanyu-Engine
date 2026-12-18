using System.Linq.Expressions;

namespace XuanYu.Runtime;

public static partial class XyrTimeEventInstructions
{
    public const string Category = "时间与事件";

    internal static void Register(XyrWorkflowRegistry registry)
    {
        registry.Register(new(XyrPeriodicTrigger.InstructionId, "周期触发", Category,
            [Name("periodTicks", "执行周期", "1", "正整数 Tick，启动时确定。"),
             Name("order", "执行顺序", "0", "整数，较小值优先。")], false, EntryOnly)
        { Description = "声明机制的周期和执行顺序。" });
        registry.Register(new(XyrEventTrigger.InstructionId, "事件触发", Category,
            [Name("eventType", "事件类型", "event", "匹配同名事件。")], false, EntryOnly)
        { Description = "声明机制订阅的事件类型。" });
        registry.Register(Clock("time.now", "获取模拟时间", "tick", XyrTimeEventOperations.Time));
        registry.Register(Clock("time.delta", "获取时间间隔", "deltaTicks", XyrTimeEventOperations.Interval));
        registry.Register(Event("event.publish", "触发事件", false));
        registry.Register(Event("event.schedule", "预约事件", true));
        registry.Register(new("event.cancel", "取消预约", Category,
            [Input("reservationId", "预约编号", "reservationId"), Target("cancelled", "取消结果")], false,
            (frame, args) => frame.SetVariable(args.Name("name"),
                XyrTimeEventOperations.Cancel(frame.Context, args.Evaluate("reservationId", frame))))
        {
            Description = "按预约编号取消尚未分发的事件，返回是否成功。",
            Compile = (step, context) => context.SetVariable(step.Arguments["name"],
                Expression.Call(typeof(XyrTimeEventOperations), nameof(XyrTimeEventOperations.Cancel), null,
                    context.Mechanism, context.Evaluate(step.Arguments["reservationId"])))
        });
    }

    private static void EntryOnly(XyrWorkflowFrame frame, XyrWorkflowArguments args) =>
        throw new InvalidOperationException("触发积木是入口声明，不能作为业务指令执行。");

    private static XyrWorkflowInstruction Clock(string id, string title, string name,
        Func<XyrMechanismContext, XuanYu.Core.Xyl.XylValue> read) =>
        new(id, title, Category, [Target(name, "结果变量")], false,
            (frame, args) => frame.SetVariable(args.Name("name"), read(frame.Context)))
        {
            Description = id == "time.delta" ? "读取周期 Tick；事件触发没有固定间隔。" : "读取当前模拟整数 Tick。",
            Compile = (step, context) => context.SetVariable(step.Arguments["name"],
                Expression.Call(read.Method, context.Mechanism))
        };

    private static XyrWorkflowParameter Name(string id, string title, string value, string help) =>
        new(id, title, XyrWorkflowParameterKind.Name) { DefaultValue = value, Help = help };

    private static XyrWorkflowParameter Target(string value, string title) =>
        Name("name", title, value, "写入工作流变量。") with { VariableTarget = true };

    private static XyrWorkflowParameter Input(string id, string title, string value) =>
        new(id, title, XyrWorkflowParameterKind.Expression) { DefaultValue = value, Help = id == "delayTicks" ? "输入正整数 Tick 延迟表达式。" : "输入预约返回的编号或对应工作流变量。", ExpectedBoolean = false };
}