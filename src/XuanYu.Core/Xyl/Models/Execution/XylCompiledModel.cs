namespace XuanYu.Core.Xyl;

public sealed partial class XylCompiledModel : IXylExecutableModel
{
    private readonly Dictionary<string, XylValue> _defaults;
    private readonly (XylModelOutput Definition, XylExpression Expression)[] _outputs;
    public XylModelDefinition Definition { get; }
    public IReadOnlyList<XylModelParameter> Parameters => Definition.Parameters;
    public IReadOnlyList<XylModelPort> OutputPorts { get; }

    private XylCompiledModel(XylModelDefinition definition,
        Dictionary<string, XylValue> defaults,
        (XylModelOutput Definition, XylExpression Expression)[] outputs)
    {
        Definition = definition;
        _defaults = defaults;
        _outputs = outputs;
        OutputPorts = Array.AsReadOnly(definition.Outputs.Select(o =>
            new XylModelPort(o.Name, o.IsBoolean, o.Unit, o.Description)).ToArray());
    }

    public IReadOnlyDictionary<string, XylValue> Evaluate(
        IReadOnlyDictionary<string, XylValue>? overrides = null)
    {
        var variables = Bind(overrides);
        var result = new Dictionary<string, XylValue>(_outputs.Length, StringComparer.Ordinal);
        foreach (var output in _outputs)
            result.Add(output.Definition.Name, EvaluateOutput(output.Definition, output.Expression, variables));
        return result;
    }

    private IReadOnlyDictionary<string, XylValue> Bind(
        IReadOnlyDictionary<string, XylValue>? overrides) =>
        XylModelContract.BindParameters(_defaults, overrides);

    private static XylValue EvaluateOutput(XylModelOutput output, XylExpression expression,
        IReadOnlyDictionary<string, XylValue> variables)
    {
        XylValue value;
        try
        {
            value = expression.Evaluate(variables);
        }
        catch (XylException error)
        {
            throw FormulaFailure(output, error);
        }
        return RequireOutputType(output, value);
    }

    private static XylModelException FormulaFailure(XylModelOutput output, XylException error) =>
        new($"输出 {output.Name}：{error.Message}", output.Name, error);

    private static XylValue RequireOutputType(XylModelOutput output, XylValue value)
    {
        if (value.IsBoolean != output.IsBoolean)
            throw new XylModelException($"输出类型不匹配：{output.Name}", output.Name);
        return value;
    }
}