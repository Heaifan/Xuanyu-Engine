namespace XuanYu.Core.Xyl;

public sealed class XylExperimentDocument
{
    public string Name { get; }
    public string Description { get; }
    public XylExperimentObjects Objects { get; }
    public XylCompiledModel Model { get; }
    public IReadOnlyList<XylParameterBinding> Bindings { get; }

    public XylExperimentDocument(string name, XylExperimentObjects objects,
        XylCompiledModel model, IReadOnlyList<XylParameterBinding> bindings,
        string description = "")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(objects);
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(bindings);
        Name = name;
        Description = description;
        Objects = objects;
        Model = model;
        Bindings = Array.AsReadOnly(bindings.ToArray());
    }

    public IReadOnlyDictionary<string, XylValue> Evaluate() =>
        Model.Evaluate(XylExperimentBindings.Resolve(Objects, Bindings));

    public XylModelTraceResult EvaluateTraced() =>
        Model.EvaluateTraced(XylExperimentBindings.Resolve(Objects, Bindings));
}