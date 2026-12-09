using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public sealed partial class XylExperimentSession
{
    public XylExperimentPlan PreviewBatchInputs(Guid modelId, IReadOnlyList<Guid?> objectIds,
        IReadOnlyDictionary<string, XylExperimentInput?> changes)
    {
        var candidate = BuildBatchInputState(modelId, objectIds, changes);
        return new XylExperimentSession { State = candidate }.Plan();
    }

    public void ApplyBatchInputs(Guid modelId, IReadOnlyList<Guid?> objectIds,
        IReadOnlyDictionary<string, XylExperimentInput?> changes)
    {
        var candidate = BuildBatchInputState(modelId, objectIds, changes);
        _ = new XylExperimentSession { State = candidate }.Plan();
        if (!ReferenceEquals(candidate, State)) Commit(candidate);
    }

    private XylExperimentSessionState BuildBatchInputState(Guid modelId, IReadOnlyList<Guid?> objectIds,
        IReadOnlyDictionary<string, XylExperimentInput?> changes)
    {
        var model = State.Models.Single(m => m.InstanceId == modelId).Model;
        var allowed = State.Objects.Length == 0 ? new Guid?[] { null } : State.Objects.Select(o => (Guid?)o.Object.Id).ToArray();
        if (objectIds.Count == 0 || objectIds.Any(id => !allowed.Contains(id)))
            throw new XylModelException("请选择当前实验中的对象。");
        var names = model.Parameters.Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        if (changes.Keys.Any(name => !names.Contains(name))) throw new XylModelException("参数不属于当前模型。");
        var inputs = new Dictionary<XylExperimentPair, IReadOnlyDictionary<string, XylExperimentInput>>(State.Inputs);
        bool changed = false;
        foreach (var id in objectIds.Distinct())
        {
            var pair = new XylExperimentPair(id, modelId);
            var values = new Dictionary<string, XylExperimentInput>(InputsFor(pair), StringComparer.Ordinal);
            foreach (var (name, source) in changes)
            {
                if (source is null) changed |= values.Remove(name);
                else if (!Equals(values.GetValueOrDefault(name), source)) { values[name] = source; changed = true; }
            }
            if (values.Count == 0) inputs.Remove(pair); else inputs[pair] = values;
        }
        return changed ? State with { Inputs = inputs } : State;
    }
}