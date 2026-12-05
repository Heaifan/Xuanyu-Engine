namespace XuanYu.Core.Xyl;

public sealed partial class XylCompiledModel
{
    private readonly Dictionary<string, XylValue> _defaults;
    private readonly (XylModelOutput Definition, XylExpression Expression)[] _outputs;
    public XylModelDefinition Definition { get; }

    private XylCompiledModel(XylModelDefinition definition,
        Dictionary<string, XylValue> defaults,
        (XylModelOutput Definition, XylExpression Expression)[] outputs)
    {
        Definition = definition;
        _defaults = defaults;
        _outputs = outputs;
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
        IReadOnlyDictionary<string, XylValue>? overrides)
    {
        if (overrides is null || overrides.Count == 0) return _defaults;
        var variables = new Dictionary<string, XylValue>(_defaults, StringComparer.Ordinal);
        foreach (var (name, value) in overrides)
        {
            if (!_defaults.TryGetValue(name, out var original))
                throw new XylModelException($"未定义模型参数：{name}");
            if (value.IsBoolean != original.IsBoolean)
                throw new XylModelException($"模型参数类型不匹配：{name}");
            variables[name] = value;
        }
        return variables;
    }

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