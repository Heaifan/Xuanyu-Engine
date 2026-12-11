using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

public sealed class XyrWorkflowArguments
{
    private readonly IReadOnlyDictionary<string, string> _names;
    private readonly IReadOnlyDictionary<string, XylExpression> _expressions;
    private readonly Action<XyrWorkflowFrame> _then;
    private readonly Action<XyrWorkflowFrame> _else;

    internal XyrWorkflowArguments(IReadOnlyDictionary<string, string> names,
        IReadOnlyDictionary<string, XylExpression> expressions,
        Action<XyrWorkflowFrame> then, Action<XyrWorkflowFrame> otherwise)
    {
        _names = names; _expressions = expressions;
        _then = then; _else = otherwise;
    }

    public string Name(string id) => _names[id];
    public XylValue Evaluate(string id, XyrWorkflowFrame frame) =>
        frame.Context.Evaluate(_expressions[id], frame.Variables);
    public void RunThen(XyrWorkflowFrame frame)
    {
        frame.Trace?.RecordBranch("THEN");
        _then(frame);
    }
    public void RunElse(XyrWorkflowFrame frame)
    {
        frame.Trace?.RecordBranch("ELSE");
        _else(frame);
    }
}