using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public sealed partial class XylExperimentSession
{
    public void ConnectObjectBinding(Guid objectId, Guid propertyId, Guid modelId, string name)
    {
        var property = State.Objects.Single(o => o.Object.Id == objectId).Object.Properties.Single(p => p.Id == propertyId);
        var parameter = State.Models.Single(m => m.InstanceId == modelId).Model.Parameters.Single(p => p.Name == name);
        if (property.Value.IsBoolean != parameter.DefaultValue.IsBoolean)
            throw new InvalidOperationException("属性与模型输入类型不匹配。");
        var pair = new XylExperimentPair(objectId, modelId);
        var binding = new XylExperimentInput.Bound(objectId, propertyId);
        if (Equals(InputsFor(pair).GetValueOrDefault(name), binding)) return;
        SetInput(pair, name, binding);
    }

    public void DisconnectObjectBinding(Guid objectId, Guid propertyId, Guid modelId, string name)
    {
        var binding = new XylExperimentInput.Bound(objectId, propertyId);
        var inputs = new Dictionary<XylExperimentPair, IReadOnlyDictionary<string, XylExperimentInput>>(State.Inputs);
        bool changed = false;
        foreach (var item in State.Objects)
        {
            var pair = new XylExperimentPair(item.Object.Id, modelId);
            if (!Equals(EffectiveInputsFor(pair).GetValueOrDefault(name), binding)) continue;
            var values = new Dictionary<string, XylExperimentInput>(InputsFor(pair), StringComparer.Ordinal);
            // 显式默认值禁止同名自动匹配在断线后立即接回。
            values[name] = new XylExperimentInput.Default(); inputs[pair] = values; changed = true;
        }
        if (changed) Commit(State with { Inputs = inputs });
    }
}