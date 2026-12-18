using System.Linq.Expressions;

namespace XuanYu.Runtime;

public static partial class XyrTimeEventInstructions
{
    private static XyrWorkflowInstruction Event(string id, string title, bool scheduled)
    {
        var parameters = new List<XyrWorkflowParameter>
        {
            Name("eventType", "事件类型", "event", "自定义事件类型，区分大小写。"),
            Name("payload", "载荷", "{}", "结构化 JSON 对象。"),
            Name("source", "来源", "none", "来源实体 GUID，或 none。")
        };
        if (scheduled)
        {
            parameters.Add(Input("delayTicks", "延迟 Tick", "1"));
            parameters.Add(Target("reservationId", "预约编号"));
        }
        return new(id, title, Category, parameters, false, (frame, args) => PrepareEvent(args, scheduled).Execute(frame, args))
        {
            Description = scheduled ? "预约未来事件并返回队列编号。" : "向当前模拟事件总线发布事件。",
            Prepare = args => PrepareEvent(args, scheduled)
        };
    }

    private static XyrPreparedWorkflowInstruction PrepareEvent(XyrWorkflowArguments args, bool scheduled)
    {
        var data = XyrWorkflowEvent.Parse(args.Name("eventType"), args.Name("payload"));
        string text = args.Name("source");
        Guid? source = text == "none" ? null : Guid.Parse(text);
        if (!scheduled)
            return new((frame, _) => XyrTimeEventOperations.Publish(frame.Context, data, source),
                (_, context) => Expression.Call(typeof(XyrTimeEventOperations), nameof(XyrTimeEventOperations.Publish),
                    null, context.Mechanism, Expression.Constant(data), SourceExpression(source)));
        string name = args.Name("name");
        return new((frame, runtime) => frame.SetVariable(name,
                XyrTimeEventOperations.Schedule(frame.Context, data, source, runtime.Evaluate("delayTicks", frame))),
            (step, context) => context.SetVariable(name,
                Expression.Call(typeof(XyrTimeEventOperations), nameof(XyrTimeEventOperations.Schedule),
                    null, context.Mechanism, Expression.Constant(data), SourceExpression(source),
                    context.Evaluate(step.Arguments["delayTicks"]))));
    }

    private static Expression SourceExpression(Guid? source) =>
        source is Guid id ? Expression.Convert(Expression.Constant(id), typeof(Guid?)) : Expression.Constant(null, typeof(Guid?));
}