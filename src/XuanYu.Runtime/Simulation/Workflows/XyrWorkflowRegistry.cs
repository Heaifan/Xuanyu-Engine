using System.Linq.Expressions;
using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

public sealed class XyrWorkflowRegistry
{
    private readonly Dictionary<string, XyrWorkflowInstruction> _instructions = new(StringComparer.Ordinal);
    internal bool HasDefaultInstructions { get; private set; }
    public IReadOnlyCollection<XyrWorkflowInstruction> Instructions => _instructions.Values;

    public void Register(XyrWorkflowInstruction instruction) =>
        _instructions.Add(instruction.Id, instruction);

    public XyrWorkflowInstruction Get(string id) =>
        _instructions.TryGetValue(id, out var instruction) ? instruction :
            throw new ArgumentException($"未知工作流指令：{id}", nameof(id));

    private static XylValue Absolute(XylValue value) => XylValue.FromNumber(Math.Abs(value.AsNumber()));

    public static XyrWorkflowRegistry CreateDefault()
    {
        var registry = new XyrWorkflowRegistry();
        registry.Register(new("set", "设置变量", "变量与数据",
            [new("name", "变量名称", XyrWorkflowParameterKind.Name),
             new("value", "值", XyrWorkflowParameterKind.Expression)], false,
            (frame, args) => frame.SetVariable(args.Name("name"), args.Evaluate("value", frame))));
        registry.Register(new("if", "条件判断", "流程控制",
            [new("condition", "条件", XyrWorkflowParameterKind.Expression)], true,
            (frame, args) =>
            {
                if (args.Evaluate("condition", frame).AsBoolean()) args.RunThen(frame);
                else args.RunElse(frame);
            }));
        registry.Register(new("output", "输出结果", "输出与诊断",
            [new("name", "输出名称", XyrWorkflowParameterKind.Name),
             new("value", "值", XyrWorkflowParameterKind.Expression)], false,
            (frame, args) => frame.SetOutput(args.Name("name"), args.Evaluate("value", frame))));
        registry.Register(new("math.abs", "绝对值", "数学",
            [new("name", "结果变量", XyrWorkflowParameterKind.Name),
             new("value", "数值", XyrWorkflowParameterKind.Expression)], false,
            (frame, args) => frame.SetVariable(args.Name("name"), Absolute(args.Evaluate("value", frame))))
        {
            Compile = (step, context) => context.SetVariable(step.Arguments["name"],
                Expression.Call(((Func<XylValue, XylValue>)Absolute).Method, context.Evaluate(step.Arguments["value"])))
        });
        registry.HasDefaultInstructions = true;
        return registry;
    }
}