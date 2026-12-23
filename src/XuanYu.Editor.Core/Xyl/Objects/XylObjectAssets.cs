using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.Xyl;

public sealed partial class XylObjectAssets(ProjectResources resources, XylObjectEditDocument document)
{
    private readonly Dictionary<Guid, (Guid AssetId, string SavedSource)> _links = [];
    public bool IsLinked(Guid id) => _links.ContainsKey(id);
    public bool IsSaved(XylExperimentObject item) => _links.TryGetValue(item.Id, out var link) &&
        link.SavedSource == XylExperimentJson.SerializeObject(item);
    public Guid? AssetId(Guid id) => _links.TryGetValue(id, out var link) ? link.AssetId : null;

    public Guid Open(string path)
    {
        var (assetId, item) = resources.OpenXylObject(path);
        Reconcile(); return LoadRegistered(assetId, item);
    }

    internal Guid LoadRegistered(Guid assetId, XylExperimentObject item)
    {
        foreach (var loaded in document.Objects)
        {
            if (AssetId(loaded.Id) == assetId) return loaded.Id;
            if (loaded.Id == item.Id)
                throw new InvalidOperationException("当前已有相同对象 GUID，请先移出工作台，或将当前对象另存为独立副本。");
        }
        document.AddLoadedDefinition(item);
        Link(item, assetId); return item.Id;
    }

    public void Unload(Guid id)
    {
        document.RemoveObject(id);
        _links.Remove(id);
        document.ClearHistory();
    }

    public string Save(Guid id, string? name = null)
    {
        var item = document.Get(id);
        string path;
        if (_links.TryGetValue(id, out var link))
        {
            Reconcile();
            if (!IsLinked(id)) throw new InvalidOperationException("对象资产已删除，请重新选择对象。");
            item = document.Get(id);
            path = resources.UpdateXylObject(link.AssetId, item);
            document.Rename(id, Path.GetFileNameWithoutExtension(path));
            Link(document.Get(id), link.AssetId);
        }
        else
        {
            path = resources.CreateXylObject(name ?? item.Name, item);
            document.Rename(id, Path.GetFileNameWithoutExtension(path));
            Link(document.Get(id), resources.ReadIdentity(path)!.Value);
            document.ClearHistory();
        }
        return path;
    }

    public (Guid ObjectId, string Path) SaveAs(Guid id, string name)
    {
        var original = document.Get(id);
        if (original.XysTemplateId.HasValue && AssetId(id) is Guid assetId)
        {
            string sourcePath = resources.XylObjectFiles().Single(p => resources.ReadIdentity(p) == assetId);
            original = resources.OpenXylObject(sourcePath).Object;
        }
        var copy = original with { Id = Guid.NewGuid(), Name = name.Trim(), XysTemplateId = null,
            Properties = original.Properties.Select(p => p with { Id = Guid.NewGuid() }).ToArray() };
        string path = resources.CreateXylObject(name, copy);
        document.AddDefinition(copy with { Name = Path.GetFileNameWithoutExtension(path) });
        Link(document.Get(copy.Id), resources.ReadIdentity(path)!.Value);
        document.ClearHistory(); return (copy.Id, path);
    }

    private void Link(XylExperimentObject item, Guid assetId) =>
        _links[item.Id] = (assetId, XylExperimentJson.SerializeObject(item));

}