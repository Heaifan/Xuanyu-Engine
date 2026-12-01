using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyaPanel
{
    private readonly Dictionary<string,TreeViewItem> _nodes=new();
    private readonly TextBlock _pageInfo=new() { FontSize=11,VerticalAlignment=Avalonia.Layout.VerticalAlignment.Center };
    private bool _buildingTree;

    public void Reload()
    {
        _library.EnsureTypedRoots();
        var folders=_library.Folders().Where(f=>Picking ? VectorAssetLibrary.FolderKind(f)==SymbolDocumentKind.Composite : VectorAssetLibrary.FolderKind(f)!=SymbolDocumentKind.None).ToArray();
        if(!folders.Contains(_folder) && !(Picking && _folder==BuiltinFolder))
            _folder=Picking?VectorAssetLibrary.Composites:VectorAssetLibrary.Elements;
        var expanded=_nodes.Where(p=>p.Value.IsExpanded).Select(p=>p.Key).ToHashSet();
        if(_nodes.Count==0) { expanded.Add(VectorAssetLibrary.Elements); expanded.Add(VectorAssetLibrary.Composites); }
        _buildingTree=true;
        try
        {
            _folders.Items.Clear(); _nodes.Clear();
            foreach(string root in Picking?new[]{VectorAssetLibrary.Composites}:new[]{VectorAssetLibrary.Elements,VectorAssetLibrary.Composites})
                _folders.Items.Add(BuildFolder(root,folders,expanded));
            if(Picking)
            {
                var builtin=new TreeViewItem { Header="内置图标",Tag=BuiltinFolder };
                _nodes.Add(BuiltinFolder,builtin); _folders.Items.Add(builtin);
            }
            for(string? parent=Path.GetDirectoryName(_folder); !string.IsNullOrEmpty(parent); parent=Path.GetDirectoryName(parent))
                if(_nodes.TryGetValue(parent,out var item)) item.IsExpanded=true;
            _folders.SelectedItem=_nodes[_folder];
        }
        finally { _buildingTree=false; }
        RefreshAssets();
    }

    private TreeViewItem BuildFolder(string folder,string[] folders,HashSet<string> expanded)
    {
        bool root=VectorAssetLibrary.IsTypedRoot(folder);
        var item=new TreeViewItem { Header=new TextBlock { Text=root?VectorAssetLibrary.FolderLabel(folder):Path.GetFileName(folder),
            FontSize=12,FontWeight=root?FontWeight.SemiBold:FontWeight.Normal },Tag=folder,
            IsExpanded=expanded.Contains(folder),ContextMenu=Picking?null:FolderMenu(folder) };
        _nodes.Add(folder,item);
        foreach(string child in folders.Where(f=>Path.GetDirectoryName(f)==folder).OrderBy(f=>f,StringComparer.OrdinalIgnoreCase))
            item.Items.Add(BuildFolder(child,folders,expanded));
        return item;
    }

    private IReadOnlyList<string> VisibleAssetEntries()
    {
        bool? animated=_motionChoice.SelectedIndex switch { 0=>false,1=>true,_=>(bool?)null };
        if(_folder==BuiltinFolder) return animated==true ? [] : _builtins!(_search.Text??"");
        return _library.FilterByMotion(_library.BrowseFolder(_folder,_search.Text??""),animated);
    }

    private void RefreshAssets()
    {
        var entries=VisibleAssetEntries();
        int pages=Math.Max(1,(entries.Count+PageSize-1)/PageSize);
        _page=Math.Clamp(_page,0,pages-1); _assets.Children.Clear(); _tiles.Clear();
        if(_selected is not null && !entries.Contains(_selected)) ClearAssetSelection();
        foreach(string path in entries.Skip(_page*PageSize).Take(PageSize))
        {
            var button=_tile(path,()=>SelectAsset(path));
            button.Background=path==_selected?EditorTheme.AccentSoft:EditorTheme.PanelBg;
            _tiles[path]=button; _assets.Children.Add(button);
        }
        if(entries.Count==0) _assets.Children.Add(new TextBlock { Text="此目录及子目录暂无匹配资产",Margin=new Thickness(12),Foreground=EditorTheme.TextSub });
        _pageInfo.Text=$"{_page+1} / {pages}";
        _status.Text=$"{(_folder==BuiltinFolder?"内置图标":VectorAssetLibrary.FolderLabel(_folder))} · {entries.Count} 项";
    }

    private void ClearAssetSelection()
    {
        _selected=null; _selection.Text="尚未选择资产"; _largePreview.Content=null;
    }
}