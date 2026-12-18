using System.Linq.Expressions;

namespace XuanYu.Runtime;

public sealed class XyrWorkflowCompileContext
{
    private readonly Func<string, Expression> _evaluate;
    private readonly Func<string, Expression, Expression> _write;
    internal Expression World { get; }
    internal Expression Mechanism { get; }

    internal XyrWorkflowCompileContext(Func<string, Expression> evaluate,
        Func<string, Expression, Expression> write, Expression world, Expression mechanism)
    {
        _evaluate = evaluate;
        _write = write;
        Mechanism = mechanism;
        World = world;
    }

    public Expression Evaluate(string source) => _evaluate(source);
    public Expression SetVariable(string name, Expression value) => _write(name, value);
}