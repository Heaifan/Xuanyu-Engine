namespace XuanYu.Core.Xyl;

public sealed partial class XylCompiledMathModel : IXylExecutableModel
{
    private sealed record Formula(XylModelOutput Definition, XylExpression Expression,
        IReadOnlyList<string> Dependencies);
    private readonly Dictionary<string, XylValue> _defaults;
    private readonly Formula[] _ordered;
    private readonly IReadOnlyDictionary<string, IXylExecutableModel> _models;
    public XylMathModelDefinition Definition { get; }
    public IReadOnlyList<XylModelParameter> Parameters => Definition.Inputs;
    public IReadOnlyList<XylModelPort> OutputPorts { get; }

    private XylCompiledMathModel(XylMathModelDefinition definition, Dictionary<string, XylValue> defaults,
        Formula[] ordered, IReadOnlyDictionary<string, IXylExecutableModel> models, XylModelPort[] ports)
    {
        Definition = definition; _defaults = defaults; _ordered = ordered; _models = models;
        OutputPorts = Array.AsReadOnly(ports);
    }

    public IReadOnlyDictionary<string, XylValue> Evaluate(IReadOnlyDictionary<string, XylValue>? overrides = null) =>
        Execute(overrides, null);

    public XylModelTraceResult EvaluateTraced(IReadOnlyDictionary<string, XylValue>? overrides = null)
    {
        var traces = new List<XylModelOutputTrace>(_ordered.Length);
        try { return new(Execute(overrides, traces), traces, null); }
        catch (XylModelException error) { return new(new(), traces, error); }
    }

    private Dictionary<string, XylValue> Execute(IReadOnlyDictionary<string, XylValue>? overrides,
        List<XylModelOutputTrace>? traces)
    {
        var values = new Dictionary<string, XylValue>(XylModelContract.BindParameters(_defaults, overrides),
            StringComparer.Ordinal);
        foreach (var formula in _ordered) values.Add(formula.Definition.Name, EvaluateFormula(formula, values, traces));
        return Definition.Outputs.ToDictionary(name => name, name => values[name], StringComparer.Ordinal);
    }

    private XylValue EvaluateFormula(Formula formula, IReadOnlyDictionary<string, XylValue> values,
        List<XylModelOutputTrace>? traces)
    {
        var definition = formula.Definition;
        try
        {
            XylValue value = traces is null ? formula.Expression.Evaluate(values, _models) : Trace(formula, values, traces);
            if (value.IsBoolean != definition.IsBoolean)
                throw new XylModelException($"公式结果类型不匹配：{definition.Name}", definition.Name);
            return value;
        }
        catch (XylException error)
        { throw new XylModelException($"公式 {definition.Name}：{error.Message}", definition.Name, error); }
    }

    private XylValue Trace(Formula formula, IReadOnlyDictionary<string, XylValue> values,
        List<XylModelOutputTrace> traces)
    {
        var trace = formula.Expression.EvaluateTraced(values, _models);
        traces.Add(new(formula.Definition.Name, trace));
        if (trace.Error is { } error) throw error;
        return trace.Value!.Value;
    }
}