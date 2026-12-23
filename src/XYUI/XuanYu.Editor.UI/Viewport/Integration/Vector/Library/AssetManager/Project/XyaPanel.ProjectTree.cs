using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyaPanel
{
    private LeftProjectPanel? _projectTree;
    private string? _lastTreePath;
    private bool _projectFolderAvailable=true;
    internal void LocateAssetInTree(string path) => (_projectTree ??
        throw new InvalidOperationException("图形资源树尚未接入。")).LocateToolResource(path);

    internal void BindProjectTree(LeftProjectPanel? tree)
    {
        if(ReferenceEquals(tree,_projectTree)) return;
        if(_projectTree is not null) _projectTree.ResourceSelectionChanged-=ProjectSelectionChanged;
        _projectTree=tree; _lastTreePath=null;
        if(tree is null) return;
        tree.ResourceSelectionChanged+=ProjectSelectionChanged;
        ReloadProject();
    }
    private void ProjectSelectionChanged()
    {
        if(!_buildingTree && _projectTree?.IsLocatingToolResource != true) Run(ReadProjectSelection);
    }
    private void ReloadProject(string? target=null)
    {
        if(_projectTree is null) return;
        _buildingTree=true;
        try { _projectTree.RefreshToolTree(target); }
        finally { _buildingTree=false; }
        ReadProjectSelection();
    }
    private void ReadProjectSelection()
    {
        var node=_projectTree?.SelectedNode;
        string? folder=node is null?null:_library.ProjectBrowseFolder(_project!.Project.RootPath,node.Path,node.IsDirectory);
        bool changed=_lastTreePath!=node?.Path || _projectFolderAvailable!=(folder is not null) || (folder is not null && _folder!=folder);
        _lastTreePath=node?.Path; _projectFolderAvailable=folder is not null;
        if(folder is not null) _folder=folder;
        if(changed) { _page=0; ClearAssetSelection(); }
        if(node is { IsDirectory:false,Kind:ProjectResourceKind.Vector } && _projectFolderAvailable && _library.Contains(node.Path))
        {
            var entries=VisibleAssetEntries(); int index=Array.IndexOf(entries.ToArray(),node.Path);
            if(index>=0) { _page=index/PageSize; _selected=node.Path; }
        }
        RefreshAssets();
    }
    private string RequireFolder()=>!ProjectMode || _projectFolderAvailable?_folder:
        throw new InvalidOperationException("请在图形资源管理器中选择目录。");
    private string CurrentFolderLabel()=>ProjectMode&&!_projectFolderAvailable?"请选择图形目录":_folder.Length==0?"图形 / 全部资产":
        _folder==BuiltinFolder?"内置图标":VectorAssetLibrary.FolderLabel(_folder);
    private void ReloadAfterChange(string? path=null)
    {
        if(ProjectMode) ReloadProject(path); else Reload();
    }
}