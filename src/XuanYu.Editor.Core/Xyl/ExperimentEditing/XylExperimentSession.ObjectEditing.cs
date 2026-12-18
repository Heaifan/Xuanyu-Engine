using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public sealed partial class XylExperimentSession
{
    public void EditObjectMaterial(Guid id, Action<XylObjectEditDocument> edit)
    {
        var document = new XylObjectEditDocument();
        document.AddDefinition(State.Objects.Single(o => o.Object.Id == id).Object);
        string before = document.Source;
        edit(document);
        var item = document.Get(id);
        if (document.Source == before) return;
        var inputs = State.Inputs.ToDictionary(p => p.Key, p =>
            (IReadOnlyDictionary<string, XylExperimentInput>)p.Value.Where(v =>
                v.Value is not XylExperimentInput.Bound b || b.ObjectId != id ||
                item.Properties.Any(property => property.Id == b.PropertyId)).ToDictionary(v => v.Key, v => v.Value));
        Commit(State with { Objects = State.Objects.Select(o => o.Object.Id == id ? o with { Object = item } : o).ToArray(), Inputs = inputs });
    }
    public void ReplaceModelMaterial(Guid id, IXylExecutableModel model)
    {
        var current = State.Models.Single(m => m.InstanceId == id);
        var parameters = model.Parameters.ToDictionary(p => p.Name, StringComparer.Ordinal);
        var inputs = State.Inputs.ToDictionary(p => p.Key, p => p.Key.ModelId != id ? p.Value :
            (IReadOnlyDictionary<string, XylExperimentInput>)p.Value.Where(v =>
                parameters.TryGetValue(v.Key, out var next) && current.Model.Parameters.Any(old =>
                    old.Name == next.Name && old.DefaultValue.IsBoolean == next.DefaultValue.IsBoolean && old.Unit == next.Unit))
                .ToDictionary(v => v.Key, v => v.Value));
        Commit(State with { Models = State.Models.Select(m => m.InstanceId == id ? m with { Model = model } : m).ToArray(), Inputs = inputs });
    }
}