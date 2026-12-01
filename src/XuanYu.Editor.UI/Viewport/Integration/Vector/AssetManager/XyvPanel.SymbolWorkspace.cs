using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly Dictionary<XyvDocument, string> _symbolFolders = [];

    private static string SymbolPrefix(XyvDocument document) => document.SymbolKind switch
    {
        SymbolDocumentKind.Primitive => "[元素] ",
        SymbolDocumentKind.Composite => "[组合] ",
        _ => ""
    };

    private void CreateSymbolPage(SymbolDocumentKind kind, string folder)
    {
        PrepareSourceEdit();
        var document = XyvDocument.CreateSymbol(kind, XyvNativeScene.Compile);
        _symbolFolders[document] = VectorAssetLibrary.FolderKind(folder)==kind?folder:VectorAssetLibrary.RootFor(kind);
        _libraryKind=SymbolDocumentKind.Primitive; _libraryFolder=VectorAssetLibrary.Elements; _externalLibrary=null; _libraryPage=0;
        ShowVectorWorkspace();
        OpenPage(document, kind == SymbolDocumentKind.Primitive ? "新建元素" : "新建组合");
        _status.Text = kind == SymbolDocumentKind.Primitive
            ? "XYA · 元素：直接绘制图形，保存至共享资产库。"
            : "XYA · 组合：拖入共享资产或右键添加引用，可使用 G/R/S 调整。";
    }
}