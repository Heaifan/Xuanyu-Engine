using XuanYu.Editor.Xya;

namespace XuanYu.Editor.Xyl;

public static class XylWorkspaceRestore
{
    public static IReadOnlyList<string> Restore(ProjectResources resources, XylObjectAssets assets, XylWorkspaceState? state)
    {
        var issues = new List<string>();
        var entries = new List<(Guid Id, string Path)>();
        foreach (string path in resources.XylObjectFiles())
        {
            try { if (resources.ReadIdentity(path) is Guid id) entries.Add((id, path)); }
            catch (Exception error) { issues.Add($"{Path.GetFileName(path)}：{error.Message}"); }
        }
        var paths = entries.ToLookup(p => p.Id, p => p.Path);
        var ids = state?.Loaded ?? paths.Select(p => p.Key).ToArray();
        foreach (var id in ids.Distinct())
        {
            var matches = paths[id].Take(2).ToArray();
            if (matches.Length != 1) { issues.Add($"对象资产缺失或身份重复：{id:D}"); continue; }
            try { var (assetId, item) = resources.OpenXylObject(matches[0]); assets.LoadRegistered(assetId, item); }
            catch (Exception error) { issues.Add($"{Path.GetFileName(matches[0])}：{error.Message}"); }
        }
        return issues;
    }
}