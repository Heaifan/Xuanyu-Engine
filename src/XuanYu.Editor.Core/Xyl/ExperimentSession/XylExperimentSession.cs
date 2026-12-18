using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public sealed record XylExperimentObjectMaterial(Guid AssetId, XylExperimentObject Object);
public sealed record XylExperimentModelEntry(Guid AssetId, string Name, IXylExecutableModel Model)
{
    // 保留首次添加的兼容身份；复制实例使用独立 GUID，资产身份始终不变。
    public Guid InstanceId { get; init; } = AssetId;
}
public sealed record XylExperimentPair(Guid? ObjectId, Guid ModelId);
public sealed record XylExperimentSessionState(XylExperimentObjectMaterial[] Objects,
    XylExperimentModelEntry[] Models, IReadOnlyDictionary<XylExperimentPair,
    IReadOnlyDictionary<string, XylExperimentInput>> Inputs, int Seed = 42, int Repetitions = 1,
    int MaxRuns = 10000);

public sealed partial class XylExperimentSession
{
    private readonly Stack<XylExperimentSessionState> _undo = new(), _redo = new();
    public XylExperimentSessionState State { get; private set; } = Empty();
    public XylExperimentResult? Result { get; private set; }
    public XylExperimentSessionState? ResultState { get; private set; }
    public bool ResultIsStale => Result is not null && !ReferenceEquals(ResultState, State);
    private static XylExperimentSessionState Empty() => new([], [], new Dictionary<XylExperimentPair,
        IReadOnlyDictionary<string, XylExperimentInput>>());
    public void Reset() { State = Empty(); _undo.Clear(); _redo.Clear(); Result = null; ResultState = null; }
    private void Commit(XylExperimentSessionState state)
    { _undo.Push(State); State = state; _redo.Clear(); }
    public bool History(bool redo)
    {
        var from = redo ? _redo : _undo; var to = redo ? _undo : _redo;
        if (!from.TryPop(out var state)) return false;
        to.Push(State); State = state; return true;
    }
    public void Configure(int seed, int repetitions, int maxRuns)
    {
        if (repetitions <= 0 || maxRuns <= 0) throw new ArgumentException("重复次数和预算必须为正整数。");
        if (State.Seed == seed && State.Repetitions == repetitions && State.MaxRuns == maxRuns) return;
        Commit(State with { Seed = seed, Repetitions = repetitions, MaxRuns = maxRuns });
    }
    public void SetInput(XylExperimentPair pair, string name, XylExperimentInput input)
    {
        var inputs = new Dictionary<XylExperimentPair, IReadOnlyDictionary<string, XylExperimentInput>>(State.Inputs);
        var values = new Dictionary<string, XylExperimentInput>(InputsFor(pair), StringComparer.Ordinal);
        values[name] = input;
        inputs[pair] = values; Commit(State with { Inputs = inputs });
    }
    public IReadOnlyDictionary<string, XylExperimentInput> InputsFor(XylExperimentPair pair) =>
        State.Inputs.GetValueOrDefault(pair) ?? new Dictionary<string, XylExperimentInput>();
    public XylExperimentPlan Plan()
    {
        var objects = new XylExperimentObjects();
        foreach (var item in State.Objects) objects.Add(item.Object);
        Guid?[] ids = State.Objects.Length == 0 ? [null] : State.Objects.Select(o => (Guid?)o.Object.Id).ToArray();
        var models = State.Models.Select(m => new XylExperimentModelMaterial(m.InstanceId, m.Model)).ToArray();
        var cases = XylExperimentCase.Matrix(ids, models, (o, m) => EffectiveInputsFor(new(o, m)), State.Repetitions);
        return XylExperimentPlan.Create(objects, cases, State.Seed, State.MaxRuns);
    }
    public void AcceptResult(XylExperimentSessionState state, XylExperimentResult result)
    { ResultState = state; Result = result; }
}