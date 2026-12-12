using System.Linq.Expressions;
using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

internal sealed class XyrCompiledWorkflowBuilder(bool partition)
{
    private const int BlockDepth = 4;
    private readonly Dictionary<string, int> _indices = new(StringComparer.Ordinal);
    private readonly List<string> _names = [];
    private bool _linear;
    private Dictionary<int, ParameterExpression>? _activeLocals;
    private List<ParameterExpression>? _declaredLocals;
    internal ParameterExpression Slots { get; } = Expression.Parameter(typeof(XyrVariableSlots), "slots");
    internal ParameterExpression Outputs { get; } = Expression.Parameter(
        typeof(Dictionary<string, XylValue>), "outputs");

    internal XyrVariableSlotLayout CreateLayout() => new(_names);

    internal Expression BuildBlock(IReadOnlyList<XyrWorkflowStep> steps, int depth = 0)
    {
        // 不在分支、分段委托或外部机制边界之间传播局部数值。
        _linear = steps.All(step => step.InstructionId is "set" or "output");
        return BuildScopedBlock(steps, depth);
    }

    private Expression BuildScopedBlock(IReadOnlyList<XyrWorkflowStep> steps, int depth)
    {
        var body = steps.Select(step => BuildStep(step, depth)).ToList();
        body.Add(Expression.Empty());
        return Expression.Block(_declaredLocals, body);
    }

    private Expression BuildBranch(IReadOnlyList<XyrWorkflowStep> steps, int depth)
    {
        if (!partition || depth < BlockDepth || steps.Count == 0)
            return BuildScopedBlock(steps, depth);

        // 分段委托共享同一次执行的变量槽位与输出，不创建新执行帧。
        var run = Expression.Lambda<Action<XyrVariableSlots, Dictionary<string, XylValue>>>(
            BuildScopedBlock(steps, 0), Slots, Outputs).Compile();
        return Expression.Invoke(Expression.Constant(run), Slots, Outputs);
    }

    private Expression BuildStep(XyrWorkflowStep step, int depth) => step.InstructionId switch
    {
        "set" => BuildSet(step.Arguments["name"], step.Arguments["value"]),
        "if" => Expression.IfThenElse(
            Expression.Call(BuildFormula(step.Arguments["condition"]), nameof(XylValue.AsBoolean), null),
            BuildBranch(step.Then ?? [], depth + 1), BuildBranch(step.Else ?? [], depth + 1)),
        "output" => Expression.Call(Outputs, "set_Item", null,
            Expression.Constant(step.Arguments["name"]), BuildFormula(step.Arguments["value"])),
        _ => throw new NotSupportedException($"不支持编译的工作流指令：{step.InstructionId}")
    };

    private Expression BuildSet(string name, string source)
    {
        int index = IndexOf(name);
        var value = BuildFormula(source);
        if (_linear && XyrCompiledExpression.KnownNumber(value) is { } number)
        {
            _activeLocals ??= [];
            if (!_activeLocals.TryGetValue(index, out var local))
            {
                local = Expression.Variable(typeof(double), name);
                _activeLocals.Add(index, local);
                (_declaredLocals ??= []).Add(local);
            }
            return Expression.Assign(local, number);
        }
        // 右侧完成编译后再取消左侧已知类型，确保 x = f(x) 仍读旧值。
        _activeLocals?.Remove(index);
        return Expression.Call(Slots, nameof(XyrVariableSlots.Write), null, Expression.Constant(index), value);
    }

    private Expression BuildFormula(string source) =>
        XylExpressionCompiler.Build(XylExpression.Parse(source), Read);

    private Expression Read(string name, int position)
    {
        int index = IndexOf(name);
        return _activeLocals is not null && _activeLocals.TryGetValue(index, out var local)
            ? Expression.Call(typeof(XylValue), nameof(XylValue.FromNumber), null, local)
            : Expression.Call(Slots, nameof(XyrVariableSlots.Read), null,
                Expression.Constant(index), Expression.Constant(position));
    }

    private int IndexOf(string name)
    {
        if (_indices.TryGetValue(name, out int index)) return index;
        index = _names.Count;
        _indices.Add(name, index);
        _names.Add(name);
        return index;
    }
}