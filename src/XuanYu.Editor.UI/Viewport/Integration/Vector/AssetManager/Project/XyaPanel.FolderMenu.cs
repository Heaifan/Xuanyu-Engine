using Avalonia.Controls;
using XuanYu.Editor.Xyv;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XyaPanel
{
    private void SelectFolder(string folder)
    {
        if(_folder==folder) return;
        _folder=folder; _page=0; ClearAssetSelection();
        if(_folders.SelectedItem!=_nodes[folder]) { _buildingTree=true; try { _folders.SelectedItem=_nodes[folder]; } finally { _buildingTree=false; } }
        if(string.IsNullOrEmpty(_search.Text)) RefreshAssets(); else _search.Text="";
    }
    private ContextMenu FolderMenu(string? folder)
    {
        var menu=LeftMenuStyle.Create();
        void Item(string title,string icon,Action action)
        {
            var item=LeftMenuStyle.Item(title,icon);
            item.Click+=(_,_)=>Run(()=>{ if(folder is not null && folder!=_folder) SelectFolder(folder); action(); });
            menu.Items.Add(item);
        }
        Item("新建文件夹","＋",NewFolder);
        if(folder is { Length: > 0 } && !VectorAssetLibrary.IsTypedRoot(folder))
        {
            Item("重命名 / 移动目录","?",RenameFolder); Item("删除空目录","×",DeleteFolder);
        }
        menu.Items.Add(LeftMenuStyle.Divider());
        Item("新建元素","＋",()=>_createSymbol(SymbolDocumentKind.Primitive,_folder));
        Item("新建组合","＋",()=>_createSymbol(SymbolDocumentKind.Composite,_folder));
        Item("导入 SVG","",()=>_ = ImportAsync()); Item("刷新","",Reload); return menu;
    }
}