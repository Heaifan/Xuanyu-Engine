namespace XuanYu.Core.Xyl;

public sealed partial class XylCompiledCompositeModel : IXylExecutableModel
{
    private sealed record CompiledStep(XylCompositeStep Definition, IXylExecutableModel Model);
    private readonly Dictionary<string, XylValue> _defaults;
    private readonly CompiledStep[] _steps;
    public XylCompositeDefinition Definition { get; }
    public IReadOnlyList<XylModelParameter> Parameters => Definition.Parameters;
    public IReadOnlyList<XylModelPort> OutputPorts { get; }

    private XylCompiledCompositeModel(XylCompositeDefinition definition,
        Dictionary<string, XylValue> defaults, CompiledStep[] steps, XylModelPort[] ports)
    {
        Definition = definition;
        _defaults = defaults;
        _steps = steps;
        OutputPorts = Array.AsReadOnly(ports);
    }

    public IReadOnlyDictionary<string, XylValue> Evaluate(
        IReadOnlyDictionary<string, XylValue>? overrides = null) => Execute(overrides, null);

    private Dictionary<string, XylValue> Execute(IReadOnlyDictionary<string, XylValue>? overrides,
        List<XylCompositeStepTrace>? traces)
    {
        var inputs = XylModelContract.BindParameters(_defaults, overrides);
        var results = new Dictionary<Guid, IReadOnlyDictionary<string, XylValue>>(_steps.Length);
        foreach (var step in _steps)
            results.Add(step.Definition.Id, EvaluateStep(step, inputs, results, traces));
        return Definition.Outputs.ToDictionary(o => o.Name,
            o => ReadSource(o.Source, inputs, results), StringComparer.Ordinal);
    }

    private static IReadOnlyDictionary<string, XylValue> EvaluateStep(CompiledStep step,
        IReadOnlyDictionary<string, XylValue> inputs,
        IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, XylValue>> results,
        List<XylCompositeStepTrace>? traces)
    {
        var bindings = step.Definition.Bindings.ToDictionary(b => b.ParameterName,
            b => ReadSource(b.Source, inputs, results), StringComparer.Ordinal);
        try
        {
            return traces is null ? step.Model.Evaluate(bindings) : TraceStep(step, bindings, traces);
        }
        catch (XylModelException error)
        {
            throw new XylModelException($"子模型 {step.Definition.Name}：{error.Message}",
                error.OutputName, error.FormulaError);
        }
    }

    private static XylValue ReadSource(XylCompositeSource source,
        IReadOnlyDictionary<string, XylValue> inputs,
        IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, XylValue>> results) =>
        source.StepId is Guid id ? results[id][source.Name] : inputs[source.Name];
}