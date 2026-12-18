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
            [new("name", "变量名称", XyrWorkflowParameterKind.Name)
                { DefaultValue = "x", Help = "写入工作流变量，供后续步骤引用。" },
             new("value", "值 / 表达式", XyrWorkflowParameterKind.Expression)
                { DefaultValue = "0", Help = "输入 XYL 表达式，可引用前面已赋值的变量。" }], false,
            (frame, args) => frame.SetVariable(args.Name("name"), args.Evaluate("value", frame)))
        { EditorKind = XyrWorkflowEditorKind.Variable, Description = "将表达式结果写入工作流变量，供后续步骤引用。" });
        registry.Register(new("if", "条件判断", "流程控制",
            [new("condition", "条件", XyrWorkflowParameterKind.Expression)
                { DefaultValue = "true", Help = "输入返回布尔值的 XYL 条件。", ExpectedBoolean = true }], true,
            (frame, args) =>
            {
                if (args.Evaluate("condition", frame).AsBoolean()) args.RunThen(frame);
                else args.RunElse(frame);
            })
        { EditorKind = XyrWorkflowEditorKind.Condition, Description = "根据布尔条件执行成立或否则分支。" });
        registry.Register(new("output", "输出结果", "输出与诊断",
            [new("name", "输出名称", XyrWorkflowParameterKind.Name)
                { DefaultValue = "result", Help = "调用方读取结果时使用的名称。" },
             new("value", "值 / 表达式", XyrWorkflowParameterKind.Expression)
                { DefaultValue = "0", Help = "输入要输出的 XYL 表达式。" }], false,
            (frame, args) => frame.SetOutput(args.Name("name"), args.Evaluate("value", frame)))
        { EditorKind = XyrWorkflowEditorKind.Output, Description = "将表达式结果写入指定名称的输出，供调用方读取。" });
        registry.Register(new("math.abs", "绝对值", "数学",
            [new("name", "结果变量", XyrWorkflowParameterKind.Name)
                { DefaultValue = "absResult", Help = "保存绝对值的变量名。" },
             new("value", "数值表达式", XyrWorkflowParameterKind.Expression)
                { DefaultValue = "0", Help = "输入数值表达式，不接受布尔值。", ExpectedBoolean = false }], false,
            (frame, args) => frame.SetVariable(args.Name("name"), Absolute(args.Evaluate("value", frame))))
        {
            EditorKind = XyrWorkflowEditorKind.Absolute, Description = "计算数值表达式的绝对值，写入结果变量。",
            Compile = (step, context) => context.SetVariable(step.Arguments["name"],
                Expression.Call(((Func<XylValue, XylValue>)Absolute).Method, context.Evaluate(step.Arguments["value"])))
        });
        registry.Register(new(XyrPeriodicTrigger.InstructionId, "周期触发", "触发",
            [new("periodTicks", "执行周期", XyrWorkflowParameterKind.Name)
                { DefaultValue = "1", Help = "正整数 Tick，模拟启动时确定。" },
             new("order", "执行顺序", XyrWorkflowParameterKind.Name)
                { DefaultValue = "0", Help = "整数，数值较小的机制先执行。" }], false,
            (_, _) => throw new InvalidOperationException("周期触发是入口声明，不能作为业务指令执行。"))
        { Description = "声明机制的周期和执行顺序。" });
        registry.HasDefaultInstructions = true;
        return registry;
    }
}