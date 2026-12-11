using System.Linq.Expressions;
using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

internal sealed class XyrCompiledWorkflowBuilder(bool partition)
{
    private const int BlockDepth = 4;
    private readonly Dictionary<string, int> _indices = new(StringComparer.Ordinal);
    private readonly List<string> _names = [];
    internal ParameterExpression Slots { get; } = Expression.Parameter(typeof(XyrVariableSlots), "slots");
    internal ParameterExpression Outputs { get; } = Expression.Parameter(
        typeof(Dictionary<string, XylValue>), "outputs");

    internal XyrVariableSlotLayout CreateLayout() => new(_names);

    internal Expression BuildBlock(IReadOnlyList<XyrWorkflowStep> steps, int depth = 0)
    {
        var body = steps.Select(step => BuildStep(step, depth)).ToList();
        body.Add(Expression.Empty());
        return Expression.Block(body);
    }

    private Expression BuildBranch(IReadOnlyList<XyrWorkflowStep> steps, int depth)
    {
        if (!partition || depth < BlockDepth || steps.Count == 0)
            return BuildBlock(steps, depth);

        // 分段委托共享同一次执行的变量槽位与输出，不创建新执行帧。
        var run = Expression.Lambda<Action<XyrVariableSlots, Dictionary<string, XylValue>>>(
            BuildBlock(steps, 0), Slots, Outputs).Compile();
        return Expression.Invoke(Expression.Constant(run), Slots, Outputs);
    }

    private Expression BuildStep(XyrWorkflowStep step, int depth) => step.InstructionId switch
    {
        "set" => Expression.Call(Slots, nameof(XyrVariableSlots.Write), null,
            Expression.Constant(IndexOf(step.Arguments["name"])), BuildFormula(step.Arguments["value"])),
        "if" => Expression.IfThenElse(
            Expression.Call(BuildFormula(step.Arguments["condition"]), nameof(XylValue.AsBoolean), null),
            BuildBranch(step.Then ?? [], depth + 1), BuildBranch(step.Else ?? [], depth + 1)),
        "output" => Expression.Call(Outputs, "set_Item", null,
            Expression.Constant(step.Arguments["name"]), BuildFormula(step.Arguments["value"])),
        _ => throw new NotSupportedException($"不支持编译的工作流指令：{step.InstructionId}")
    };

    private Expression BuildFormula(string source) =>
        XylExpressionCompiler.Build(XylExpression.Parse(source), (name, position) =>
            Expression.Call(Slots, nameof(XyrVariableSlots.Read), null,
                Expression.Constant(IndexOf(name)), Expression.Constant(position)));

    private int IndexOf(string name)
    {
        if (_indices.TryGetValue(name, out int index)) return index;
        index = _names.Count;
        _indices.Add(name, index);
        _names.Add(name);
        return index;
    }
}