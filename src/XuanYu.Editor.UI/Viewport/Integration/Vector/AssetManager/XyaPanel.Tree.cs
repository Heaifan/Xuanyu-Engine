using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyaPanel
{
    private readonly Dictionary<string,TreeViewItem> _nodes=new();
    private readonly TextBlock _pageInfo=new() { FontSize=11,VerticalAlignment=VerticalAlignment.Center };
    private readonly StackPanel _pagination=new() { Orientation=Orientation.Horizontal,Spacing=4 };
    private bool _buildingTree;

    public void Reload()
    {
        _library.EnsureTypedRoots();
        if(ProjectMode) { ReloadProject(); return; }
        bool unitsOnly=Picking && !_managedPicker;
        var folders=_library.Folders().Where(f=>unitsOnly ? VectorAssetLibrary.FolderKind(f)==SymbolDocumentKind.Composite : VectorAssetLibrary.FolderKind(f)!=SymbolDocumentKind.None).ToArray();
        if(!folders.Contains(_folder) && !(_builtins is not null && _folder==BuiltinFolder))
            _folder=unitsOnly?VectorAssetLibrary.Composites:VectorAssetLibrary.Elements;
        var expanded=_nodes.Where(p=>p.Value.IsExpanded).Select(p=>p.Key).ToHashSet();
        if(_nodes.Count==0) { expanded.Add(VectorAssetLibrary.Elements); expanded.Add(VectorAssetLibrary.Composites); }
        _buildingTree=true;
        try
        {
            _folders.Items.Clear(); _nodes.Clear();
            var roots=unitsOnly?new[]{VectorAssetLibrary.Composites}:new[]{VectorAssetLibrary.Elements,VectorAssetLibrary.Composites};
            for(int i=0;i<roots.Length;i++)
                _folders.Items.Add(BuildFolder(roots[i],folders,expanded,0,[],i==roots.Length-1));
            if(_builtins is not null)
            {
                var builtin=new TreeViewItem { Header=EditorNativeTreeLayout.Caption("内置图标",true),Tag=BuiltinFolder };
                EditorNativeTreeLayout.Apply(builtin,0,[],true);
                _nodes.Add(BuiltinFolder,builtin); _folders.Items.Add(builtin);
            }
            for(string? parent=Path.GetDirectoryName(_folder); !string.IsNullOrEmpty(parent); parent=Path.GetDirectoryName(parent))
                if(_nodes.TryGetValue(parent,out var item)) item.IsExpanded=true;
            _folders.SelectedItem=_nodes[_folder];
        }
        finally { _buildingTree=false; }
        RefreshAssets();
    }
    private TreeViewItem BuildFolder(string folder,string[] folders,HashSet<string> expanded,int depth,bool[] continuations,bool last)
    {
        bool root=VectorAssetLibrary.IsTypedRoot(folder);
        var item=new TreeViewItem { Header=EditorNativeTreeLayout.Caption(root?VectorAssetLibrary.FolderLabel(folder):Path.GetFileName(folder),root),Tag=folder,
            IsExpanded=expanded.Contains(folder),ContextMenu=Picking?null:FolderMenu(folder) };
        _nodes.Add(folder,item);
        var children=folders.Where(f=>Path.GetDirectoryName(f)==folder).OrderBy(f=>f,StringComparer.OrdinalIgnoreCase).ToArray();
        bool[] next=depth==0?[]:[..continuations,!last];
        for(int i=0;i<children.Length;i++) item.Items.Add(BuildFolder(children[i],folders,expanded,depth+1,next,i==children.Length-1));
        EditorNativeTreeLayout.Apply(item,depth,continuations,last); return item;
    }
    private IReadOnlyList<string> VisibleAssetEntries()
    {
        bool? animated=_motionChoice.SelectedIndex switch { 0=>false,1=>true,_=>(bool?)null };
        if(ProjectMode) return _projectFolderAvailable?_library.FilterByMotion(_library.BrowseProjectFolder(_folder,_search.Text??""),animated):[];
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
            var button=_tile(path,()=>
            {
                SelectAsset(path);
                if(ProjectMode) LocateAssetInTree(path);
            });
            EditorCollectionStyles.PaintAssetCard(button,path==_selected); _tiles[path]=button; _assets.Children.Add(button);
        }
        if(entries.Count==0) _assets.Children.Add(new TextBlock { Text=ProjectMode&&!_projectFolderAvailable?"请先选择图形目录":"此目录及子目录暂无匹配资产",
            Classes={EditorFeedbackStyles.EmptyClass} });
        EditorNavigationLayout.FillPagination(_pagination,_page,pages,next=>Run(()=>{ if(next!=_page) { _page=next; RefreshAssets(); } }));
        _pageInfo.Text=$"共 {entries.Count} 项 · {_page+1} / {pages} 页";
        string label=CurrentFolderLabel(); _directoryCaption.Text=label; ToolTip.SetTip(_directoryCaption,label);
        _status.Text=$"{label} · {entries.Count} 项";
        if(ProjectMode && _selected is { } selected) ShowAssetDetails(selected);
    }
    private void ClearAssetSelection()
    {
        _selected=null; _selection.Text="尚未选择资产"; _largePreview.Content=null;
        if(ProjectMode) ShowEmptyDetails();
    }
}