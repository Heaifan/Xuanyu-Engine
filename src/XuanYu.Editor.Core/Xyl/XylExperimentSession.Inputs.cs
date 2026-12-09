using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public sealed partial class XylExperimentSession
{
    public void ResetInput(XylExperimentPair pair, string name)
    {
        var values = new Dictionary<string, XylExperimentInput>(InputsFor(pair), StringComparer.Ordinal);
        if (!values.Remove(name)) return;
        var inputs = new Dictionary<XylExperimentPair, IReadOnlyDictionary<string, XylExperimentInput>>(State.Inputs);
        if (values.Count == 0) inputs.Remove(pair); else inputs[pair] = values;
        Commit(State with { Inputs = inputs });
    }

    public IReadOnlyDictionary<string, XylExperimentInput> EffectiveInputsFor(XylExperimentPair pair)
    {
        var model = State.Models.First(m => m.InstanceId == pair.ModelId).Model;
        var item = State.Objects.FirstOrDefault(o => o.Object.Id == pair.ObjectId)?.Object;
        var values = new Dictionary<string, XylExperimentInput>(InputsFor(pair), StringComparer.Ordinal);
        if (item is null) return values;
        foreach (var parameter in model.Parameters)
        {
            if (values.ContainsKey(parameter.Name)) continue;
            var property = item.Properties.FirstOrDefault(p => p.Name == parameter.Name &&
                p.Value.IsBoolean == parameter.DefaultValue.IsBoolean && p.Unit == parameter.Unit);
            if (property is not null) values.Add(parameter.Name, new XylExperimentInput.Bound(item.Id, property.Id));
        }
        return values;
    }
}