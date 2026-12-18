using System.Linq.Expressions;
using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

internal sealed partial class XyrCompiledWorkflowBuilder
{
    private Expression BuildNative(XyrWorkflowStep step)
    {
        var instruction = prepared?.GetValueOrDefault(step.Id) ?? registry.Get(step.InstructionId);
        var emit = instruction.Compile!;
        if (_activeLocals is not { Count: > 0 } locals)
            return emit(step, new(BuildFormula, (name, value) => BuildWrite(IndexOf(name), value), World, Mechanism));

        // 发射器可先构造读表达式再安排写入。按实际写集处理同名局部，不能依赖构造顺序。
        var reads = new Dictionary<Expression, (string Name, int Position)>();
        var writes = new HashSet<string>(StringComparer.Ordinal);
        Expression ReadNative(string name, int position)
        {
            var value = Read(name, position);
            if (locals.ContainsKey(name)) reads.Add(value, (name, position));
            return value;
        }
        Expression WriteNative(string name, Expression value)
        {
            if (locals.ContainsKey(name)) writes.Add(name);
            return BuildWrite(IndexOf(name), value);
        }
        var body = emit(step, new(source => XylExpressionCompiler.Build(XylExpression.Parse(source), ReadNative),
            WriteNative, World, Mechanism));
        if (writes.Count == 0) return body;

        // 即使写入是有条件的，未写入路径也必须能从槽中读到进入步骤前的值。
        var sequence = new List<Expression>();
        foreach (string name in writes)
        {
            sequence.Add(BuildWrite(IndexOf(name), Read(name, 0)));
            locals.Remove(name);
        }
        sequence.Add(new NativeReads(reads, writes, Read).Visit(body));
        return Expression.Block(sequence);
    }

    private sealed class NativeReads(Dictionary<Expression, (string Name, int Position)> reads,
        HashSet<string> writes, Func<string, int, Expression> read) : ExpressionVisitor
    {
        protected override Expression VisitMethodCall(MethodCallExpression node) =>
            reads.TryGetValue(node, out var item) && writes.Contains(item.Name)
                ? read(item.Name, item.Position)
                : base.VisitMethodCall(node);
    }
}