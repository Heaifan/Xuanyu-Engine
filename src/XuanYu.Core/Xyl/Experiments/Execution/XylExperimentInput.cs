namespace XuanYu.Core.Xyl;

public abstract record XylExperimentInput
{
    private XylExperimentInput() { }
    public sealed record Default : XylExperimentInput;
    public sealed record Fixed(XylValue Value) : XylExperimentInput;
    public sealed record Bound(Guid ObjectId, Guid PropertyId) : XylExperimentInput;
    public sealed record Range(double Start, double End, double Step) : XylExperimentInput;
    public sealed record Sequence(IReadOnlyList<XylValue> Values) : XylExperimentInput;
    public sealed record Uniform(double Minimum, double Maximum) : XylExperimentInput;
}

public sealed record XylExperimentModelMaterial(Guid Id, IXylExecutableModel Model);

public sealed record XylExperimentCase(Guid? ObjectId, Guid ModelId, IXylExecutableModel Model,
    IReadOnlyDictionary<string, XylExperimentInput> Inputs, int Repetitions = 1)
{
    public static IReadOnlyList<XylExperimentCase> Matrix(IReadOnlyList<Guid?> objectIds,
        IReadOnlyList<XylExperimentModelMaterial> models,
        Func<Guid?, Guid, IReadOnlyDictionary<string, XylExperimentInput>> configure,
        int repetitions = 1)
    {
        var cases = new List<XylExperimentCase>();
        foreach (var objectId in objectIds)
            foreach (var model in models)
                cases.Add(new(objectId, model.Id, model.Model, configure(objectId, model.Id), repetitions));
        return cases.AsReadOnly();
    }
}