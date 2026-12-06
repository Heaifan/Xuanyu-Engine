using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.Xyl;

public sealed class XylObjectAssets(ProjectResources resources, XylObjectEditDocument document)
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
        }
        document.ClearHistory(); return path;
    }

    public (Guid ObjectId, string Path) SaveAs(Guid id, string name)
    {
        var original = document.Get(id);
        var copy = original with { Id = Guid.NewGuid(), Name = name.Trim(),
            Properties = original.Properties.Select(p => p with { Id = Guid.NewGuid() }).ToArray() };
        string path = resources.CreateXylObject(name, copy);
        document.AddDefinition(copy with { Name = Path.GetFileNameWithoutExtension(path) });
        Link(document.Get(copy.Id), resources.ReadIdentity(path)!.Value);
        document.ClearHistory(); return (copy.Id, path);
    }

    private void Link(XylExperimentObject item, Guid assetId) =>
        _links[item.Id] = (assetId, XylExperimentJson.SerializeObject(item));

    public bool Reconcile()
    {
        if (_links.Count == 0) return false;
        var loaded = document.Objects.Select(o => o.Id).ToHashSet();
        var paths = resources.XylObjectFiles().Select(path => (Path: path, Id: resources.ReadIdentity(path)))
            .Where(pair => pair.Id.HasValue).ToLookup(pair => pair.Id!.Value, pair => pair.Path);
        bool changed = false;
        foreach (var (id, link) in _links.ToArray())
        {
            if (!loaded.Contains(id)) { _links.Remove(id); document.ClearHistory(); continue; }
            var matches = paths[link.AssetId].Take(2).ToArray();
            if (matches.Length == 0) { Unload(id); changed = true; continue; }
            if (matches.Length != 1) continue;
            var saved = XylExperimentJson.DeserializeObject(link.SavedSource);
            string name = Path.GetFileNameWithoutExtension(matches[0]);
            if (name == saved.Name) continue;
            document.Rename(id, name);
            Link(saved with { Name = name }, link.AssetId);
            changed = true;
        }
        if (changed) document.ClearHistory();
        return changed;
    }
}