using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly Dictionary<XyvDocument, string> _symbolFolders = [];

    internal void CreateProjectSymbol(SymbolDocumentKind kind, string folder) => Run(() => CreateSymbolPage(kind, folder));

    private static string SymbolPrefix(XyvDocument document) => document.SymbolKind switch
    {
        SymbolDocumentKind.Primitive => "[元素] ",
        SymbolDocumentKind.Composite => "[组合] ",
        _ => ""
    };

    private void CreateSymbolPage(SymbolDocumentKind kind, string folder)
    {
        _ = _sharedLibrary;
        PrepareSourceEdit();
        var document = XyvDocument.CreateSymbol(kind, XyvNativeScene.Compile);
        _symbolFolders[document] = VectorAssetLibrary.FolderKind(folder)==kind?folder:VectorAssetLibrary.RootFor(kind);
        _libraryKind=SymbolDocumentKind.Primitive; _libraryFolder=VectorAssetLibrary.Elements; _libraryPage=0;
        ShowVectorWorkspace();
        OpenPage(document, kind == SymbolDocumentKind.Primitive ? "新建元素" : "新建组合");
        _status.Text = kind == SymbolDocumentKind.Primitive
            ? "XYA · 元素：直接绘制图形，保存至当前项目。"
            : "XYA · 组合：拖入项目资产或右键添加引用，可使用 G/R/S。";
    }
}