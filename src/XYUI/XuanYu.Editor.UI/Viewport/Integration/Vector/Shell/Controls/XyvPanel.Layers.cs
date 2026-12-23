namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private void WireLayerActions()
    {
        _layers.RowVisibilityRequested += id => Run(() => ToggleLayerRow(id));
        _layers.RowLockRequested += id => Run(() => ToggleLayerLock(id));
        _layers.InstanceClipRequested += () => Run(ChooseReferenceClip);
        _layers.InstanceUnclipRequested += () => Run(() => ApplyClip(true));
        _layers.ReleaseClipRequested += () => Run(() => EditLayer(i => { _document.ReleaseClip(i); return i; }));
        _layers.DropRequested += (ids, target, drop) => Run(() => MoveLayerRows(ids, target, drop));
        _layers.SoloRequested += ToggleLayerSolo;
        _layers.RenameRequested+=()=>Run(RenameSelected); _layers.DeleteRequested+=()=>Run(DeleteSelected);
        _layers.MoveRequested+=d=>Run(()=>MoveSelected(d)); _layers.GroupRequested+=()=>Run(GroupSelected);
        _layers.UngroupRequested+=()=>Run(UngroupSelected); _layers.VisibilityRequested+=()=>Run(ToggleSelectedVisibility);
        _layers.SelectionChanged += LayerSelectionChanged;
    }
    private void RenameSelected()
    {
        PrepareSourceEdit(); if(_layers.SelectedIndex<0) throw new InvalidOperationException("请先选择图层。");
        var id=_layers.SelectedId;
        _layers.BeginRename(name=>Run(()=>
        {
            PrepareSourceEdit(); if (_animationMode) PauseAnimation();
            int i=_document.IndexOf(id); _document.RenameLayer(i,name); Refresh(i);
            if (_animationMode) EnterAnimation(false);
        }));
    }
    private void DeleteSelected() => DeleteLayerRows(_layers.SelectedIds);
    private void DeleteLayerRows(Guid[] ids)
    {
        if(ids.Length==0) throw new InvalidOperationException("请先选择要删除的图层。");
        PrepareSourceEdit(); if (_animationMode) PauseAnimation();
        _document.DeleteLayersById(ids);
        Refresh(-1); if (_animationMode) EnterAnimation(false); _layers.FocusSelection();
        _status.Text="XYV · 已删除图层，可撤销。";
    }
    private void EditLayer(Func<int,int> action)
    {
        PrepareSourceEdit(); if (_animationMode) PauseAnimation();
        if (_layers.SelectedIndex<0) throw new InvalidOperationException("请先选择图层。");
        Refresh(action(_layers.SelectedIndex)); if (_animationMode) EnterAnimation(false);
    }
    private void MoveSelected(int delta)=>EditLayer(i=>
    {
        var id=_document.Tree[i].Id;
        _document.MoveLayer(i,_document.SiblingTarget(i,delta)); return _document.IndexOf(id);
    });
    private void GroupSelected()
    {
        PrepareSourceEdit(); if (_animationMode) PauseAnimation();
        Refresh(_document.GroupLayers(_layers.SelectedIndices));
        if (_animationMode) EnterAnimation(false);
    }
    private void UngroupSelected()=>EditLayer(i=>_document.Ungroup(i));
    private void ToggleSelectedVisibility() => SetSelectedLayerVisibility(!_layers.SelectedIndices.Any(i => _document.Tree[i].Visible));
    private void AlignSelected(bool horizontal,bool center)
    {
        PrepareSourceEdit(); if (_animationMode) PauseAnimation();
        var indices=_layers.SelectedIndices; _document.AlignLayers(indices,horizontal,center); Refresh(_layers.SelectedIndex);
        if (_animationMode) EnterAnimation(false);
    }
    private void ToggleLayerLock(Guid id)
    {
        PrepareSourceEdit(); if (_animationMode) PauseAnimation();
        int index = _document.IndexOf(id);
        if(index<0) throw new InvalidOperationException("图层已变化。");
        var selected = _layers.SelectedIds;
        _document.SetLayerLocked(index,!_document.IsLayerDirectlyLocked(index));
        Refresh(_document.IndexOf(selected.FirstOrDefault()));
        if(selected.Length>1) _layers.SelectIds(selected);
        if(_animationMode) EnterAnimation(false);
    }
}