using System.Linq.Expressions;
using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

internal sealed partial class XyrCompiledWorkflowBuilder
{
    private Expression BuildNativeStep(XyrWorkflowStep step)
    {
        var emit = registry.Get(step.InstructionId).Compile!;
        if (_activeLocals is not { Count: > 0 } locals)
            return emit(step, new(BuildFormula, (name, value) => BuildWrite(IndexOf(name), value)));

        List<Expression>? sync = null;
        void Materialize(string name)
        {
            if (!locals.Remove(name, out var local)) return;
            // 不猜发射器内的读写次序或分支。只同步它通过编译上下文引用的变量。
            (sync ??= []).Add(BuildWrite(IndexOf(name),
                Expression.Call(typeof(XylValue), nameof(XylValue.FromNumber), null, local)));
        }
        Expression Evaluate(string source) => XylExpressionCompiler.Build(XylExpression.Parse(source), (name, position) =>
        {
            Materialize(name);
            return ReadSlot(name, position);
        });
        Expression SetVariable(string name, Expression value)
        {
            Materialize(name);
            return BuildWrite(IndexOf(name), value);
        }
        var body = emit(step, new(Evaluate, SetVariable));
        if (sync is null) return body;
        sync.Add(body);
        return Expression.Block(sync);
    }
}
