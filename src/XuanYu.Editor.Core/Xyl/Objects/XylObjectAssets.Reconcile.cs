using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public sealed partial class XylObjectAssets
{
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
            if (saved.XysTemplateId.HasValue)
            {
                XylExperimentObject current;
                try { current = resources.OpenXylObject(matches[0]).Object; }
                catch (Exception error) when (error is IOException or InvalidDataException or
                    ArgumentException or InvalidOperationException or System.Text.Json.JsonException)
                { current = saved with { Name = name, Properties = [] }; }
                if (XylExperimentJson.SerializeObject(current) == link.SavedSource) continue;
                document.ReplaceLoaded(current); Link(current, link.AssetId); changed = true; continue;
            }
            if (name == saved.Name) continue;
            document.Rename(id, name);
            Link(saved with { Name = name }, link.AssetId);
            changed = true;
        }
        if (changed) document.ClearHistory();
        return changed;
    }
}