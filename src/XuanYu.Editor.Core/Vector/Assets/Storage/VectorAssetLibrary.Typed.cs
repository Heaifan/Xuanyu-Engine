namespace XuanYu.Editor.Xyv;

public sealed partial class VectorAssetLibrary
{
    public const string Elements = "Elements", Composites = "Composites";
    public static SymbolDocumentKind FolderKind(string folder) => folder.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[0] switch
    {
        Elements => SymbolDocumentKind.Primitive,
        Composites => SymbolDocumentKind.Composite,
        _ => SymbolDocumentKind.None
    };
    public static string RootFor(SymbolDocumentKind kind) => kind == SymbolDocumentKind.Composite ? Composites : Elements;
    public string FolderOf(string path)
    {
        string folder = Path.GetRelativePath(DirectoryPath, Path.GetDirectoryName(path)!);
        return folder == "." ? "" : folder;
    }
    public void EnsureTypedRoots()
    {
        Directory.CreateDirectory(Folder(Elements)); Directory.CreateDirectory(Folder(Composites));
    }
    public IReadOnlyList<string> TypedFolders(SymbolDocumentKind kind)
    {
        EnsureTypedRoots(); return Folders().Where(f => FolderKind(f) == kind).ToArray();
    }
    public static string FolderLabel(string folder) => folder.Length == 0 ? "未分类目录" :
        string.Join(" / ", folder.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Select(s => s switch
        { Elements => "元素库", Composites => "组合库", _ => s }));
    public static bool IsTypedRoot(string folder) => folder is Elements or Composites;

    public string SaveTyped(string folder, string name, XyvDocument document)
    {
        var kind = document.ReferenceIds.Count > 0 ? SymbolDocumentKind.Composite : SymbolDocumentKind.Primitive;
        if (document.SymbolKind == SymbolDocumentKind.Composite && kind != SymbolDocumentKind.Composite)
            throw new InvalidOperationException("组合只能包含资产引用；请先将几何另存为元素。");
        if (FolderKind(folder) != kind) folder = RootFor(kind);
        return Save(folder, name, document.WithAssetKind(kind));
    }
    public void OpenAsset(string path, XyvDocument document)
    {
        using var input = OpenResolved(path);
        document.Open(input);
    }
    public MemoryStream OpenResolved(string path, bool baseFrame = false)
    {
        path = AssetPath(path);
        var root = XyvDocument.ResolveAssetRoot(this, path);
        if (baseFrame) root = XyvDocument.MaterializeInstanceClips(XyvSvgAnimationReader.BaseFrame(root));
        var output = new MemoryStream(); root.Save(output); output.Position = 0; return output;
    }
    private void WriteAsset(string path, XyvDocument document, Stream target)
    {
        var kind = FolderKind(FolderOf(path));
        if (kind == SymbolDocumentKind.None) { document.SaveEditable(target); return; }
        document.WriteTypedAsset(kind, target);
    }
    private void RequireSameLibrary(string sourceFolder, string targetFolder)
    {
        if (FolderKind(sourceFolder) != FolderKind(targetFolder))
            throw new InvalidOperationException("不同类型目录之间不能直接移动；请使用另存为。");
    }
}