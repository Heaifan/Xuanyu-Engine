using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.Xyl;

public sealed partial class XylExperimentSession
{
    public void AddObject(ProjectResources resources, string path)
    {
        var (id, item) = resources.OpenXylObject(path);
        AddObject(id, item);
    }
    public void AddObject(Guid assetId, XylExperimentObject item)
    {
        if (State.Objects.Any(o => o.AssetId == assetId)) return;
        if (State.Objects.Any(o => o.Object.Id == item.Id))
            throw new InvalidOperationException("实验中已存在相同对象 GUID。");
        var objects = new XylExperimentObjects(); objects.Add(item with { XysTemplateId = null });
        Commit(State with { Objects = [..State.Objects, new(assetId, objects.Get(item.Id))] });
    }
    public void AddModel(ProjectResources resources, string path)
    {
        var (id, model) = resources.OpenXylModel(path);
        AddModel(new(id, Path.GetFileNameWithoutExtension(path), model));
    }
    public void AddModel(XylExperimentModelEntry model)
    {
        if (State.Models.Any(m => m.AssetId == model.AssetId)) return;
        Commit(State with { Models = [..State.Models, model] });
    }
    public void RenameObject(Guid id, string name) => EditObject(id, o => o with { Name = Name(name) });
    public void RenameModel(Guid id, string name)
    {
        string value = Name(name);
        Commit(State with { Models = State.Models.Select(m => m.InstanceId == id ? m with { Name = value } : m).ToArray() });
    }
    public void SetProperty(Guid id, Guid property, XylValue value) => EditObject(id, o => o with
    { Properties = Array.AsReadOnly(o.Properties.Select(p => p.Id == property ? p with { Value = value } : p).ToArray()) });
    private void EditObject(Guid id, Func<XylExperimentObject, XylExperimentObject> edit)
    {
        Commit(State with { Objects = State.Objects.Select(m => m.Object.Id == id ? m with { Object = edit(m.Object) } : m).ToArray() });
    }
    private static string Name(string value)
    { ArgumentException.ThrowIfNullOrWhiteSpace(value); return value.Trim(); }
    public void RemoveObject(Guid id) => RemoveMaterials([id], []);
    public void RemoveModel(Guid id) => RemoveMaterials([], [id]);
    public void RemoveMaterials(IReadOnlyCollection<Guid> objectIds, IReadOnlyCollection<Guid> modelIds)
    {
        var objects = State.Objects.Where(o => !objectIds.Contains(o.Object.Id)).ToArray();
        var models = State.Models.Where(m => !modelIds.Contains(m.InstanceId)).ToArray();
        if (objects.Length == State.Objects.Length && models.Length == State.Models.Length) return;
        var inputs = State.Inputs.Where(p => !(p.Key.ObjectId is Guid id && objectIds.Contains(id)) &&
            !modelIds.Contains(p.Key.ModelId)).ToDictionary(p => p.Key,
            p => (IReadOnlyDictionary<string, XylExperimentInput>)p.Value.Where(v =>
                v.Value is not XylExperimentInput.Bound b || !objectIds.Contains(b.ObjectId)).ToDictionary(v => v.Key, v => v.Value));
        Commit(State with { Objects = objects, Models = models, Inputs = inputs });
    }
}