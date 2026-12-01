namespace XuanYu.Editor.Xyv;

public sealed partial class VectorAssetLibrary
{
    public IReadOnlyList<string> BrowseFolder(string folder, string query = "")
    {
        if (FolderKind(folder) == SymbolDocumentKind.None)
            throw new ArgumentException("请选择元素库或组合库。", nameof(folder));
        string directory = Folder(folder);
        return Search(query).Where(path => IsUnder(directory, path)).ToArray();
    }

    public IReadOnlyList<string> FilterByMotion(IReadOnlyList<string> entries, bool? animated, bool resolveReferences = true)
    {
        if (animated is null) return entries;
        return entries.Where(path => ReadAssetMotion(path, resolveReferences) == animated).ToArray();
    }

    private bool? ReadAssetMotion(string path, bool resolveReferences)
    {
        try
        {
            var root = resolveReferences ? XyvDocument.ResolveAssetRoot(this, path) : XyvDocument.ReadAssetRoot(path);
            return root.Descendants().Any(XyvSvgAnimationReader.IsAnimation);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"[XYA/分类] {path}：{error.Message}；请在全部类型中检查资产。");
            return null;
        }
    }
}