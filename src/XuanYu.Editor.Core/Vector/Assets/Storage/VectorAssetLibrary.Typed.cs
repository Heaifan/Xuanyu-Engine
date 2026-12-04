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
        if (_projectResources is { } project) project.EnsureGraphicsRoots();
        else { Directory.CreateDirectory(Folder(Elements)); Directory.CreateDirectory(Folder(Composites)); }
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

    public string ExportTyped(string folder, string name, XyvDocument document)
    {
        var kind = FolderKind(folder);
        if (kind == SymbolDocumentKind.None) throw new ArgumentException("请选择元素库或组合库。");
        if (kind == SymbolDocumentKind.Primitive && document.ReferenceIds.Count > 0)
            throw new InvalidOperationException("含资产引用的文档请导出为组合，或先解除引用。");
        if (kind != SymbolDocumentKind.Composite || document.ReferenceIds.Count > 0)
            return Save(folder, name, document.WithAssetKind(kind));
        return ExportGeometryAsComposite(folder, name, document);
    }

    private string ExportGeometryAsComposite(string folder, string name, XyvDocument document)
    {
        name = Name(name);
        string elementName = name + "-元素";
        string target = Path.Combine(Folder(folder), name + ".svg");
        string element = Path.Combine(Folder(Elements), elementName + ".svg");
        if (File.Exists(target) || File.Exists(Sidecar(target)) || File.Exists(element) || File.Exists(Sidecar(element)))
            throw new IOException("组合或配套元素已存在，请更换资产名称。");
        string path = Save(Elements, elementName, document.WithAssetKind(SymbolDocumentKind.Primitive));
        try
        {
            var composite = document.CreateReferenceAsset(this, GetOrCreateId(path));
            return Save(folder, name, composite);
        }
        catch { Delete(path); throw; }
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