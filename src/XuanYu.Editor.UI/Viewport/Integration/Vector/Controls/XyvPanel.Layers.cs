using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private Control BuildLayers()
    {
        var body=new Grid { RowDefinitions=new("Auto,24,*") }; Place(body,_layers,2);
        var actions=new Grid { ColumnDefinitions=new("*,*,*,*,*,*,*,*"), RowDefinitions=new("24"),
            Background=EditorTheme.PanelHeaderBg };
        LayerAction(actions,"重命名","M2 12 L11 3 L14 6 L5 15 H2 Z",RenameSelected);
        LayerAction(actions,"删除","M3 4 H13 M5 4 V14 H11 V4 M6 2 H10",DeleteSelected);
        LayerAction(actions,"上移","M3 8 L8 3 L13 8 M8 3 V14",()=>MoveSelected(1));
        LayerAction(actions,"下移","M3 8 L8 13 L13 8 M8 2 V13",()=>MoveSelected(-1));
        LayerAction(actions,"置顶","M2 2 H14 M3 10 L8 5 L13 10 M8 5 V15",()=>MoveSelected(int.MaxValue));
        LayerAction(actions,"置底","M2 14 H14 M3 6 L8 11 L13 6 M8 1 V11",()=>MoveSelected(int.MinValue));
        LayerAction(actions,"组合","M2 2 H11 V11 H2 Z M5 5 H14 V14 H5 Z",GroupSelected);
        LayerAction(actions,"拆组","M1 1 H7 V7 H1 Z M9 9 H15 V15 H9 Z",UngroupSelected);
        _layers.RowVisibilityRequested += id => Run(() => ToggleLayerRow(id));
        _layers.DropRequested += (ids, target, drop) => Run(() => MoveLayerRows(ids, target, drop));
        _layers.SoloRequested += ToggleLayerSolo;
        _layers.RenameRequested+=()=>Run(RenameSelected); _layers.DeleteRequested+=()=>Run(DeleteSelected);
        _layers.MoveRequested+=d=>Run(()=>MoveSelected(d)); _layers.GroupRequested+=()=>Run(GroupSelected);
        _layers.UngroupRequested+=()=>Run(UngroupSelected); _layers.VisibilityRequested+=()=>Run(ToggleSelectedVisibility);
        _layers.SelectionChanged += LayerSelectionChanged;
        var visibility = new Grid { ColumnDefinitions = new("*,*,*"), Background = EditorTheme.PanelHeaderBg };
        LayerAction(visibility,"显示选中图层","M1 8 Q8 0 15 8 Q8 16 1 8 Z M6 8 L8 6 10 8 8 10 Z",()=>SetSelectedLayerVisibility(true));
        LayerAction(visibility,"隐藏选中图层","M1 8 Q8 0 15 8 Q8 16 1 8 Z M2 2 L14 14",()=>SetSelectedLayerVisibility(false));
        _soloLayerButton = IconAction("隔离选中图层 / 恢复","M1 5 V1 H5 M11 1 H15 V5 M15 11 V15 H11 M5 15 H1 V11 M5 5 H11 V11 H5 Z",ToggleLayerSolo);
        Place(visibility,_soloLayerButton,0,2); Place(body,visibility,1);
        Place(body,actions,0); return Section("图层（Ctrl 多选）",body);
    }
    private void LayerAction(Grid panel,string label,string geometry,Action action) =>
        Place(panel,IconAction(label,geometry,action),0,panel.Children.Count);

    private void RenameSelected()
    {
        PrepareEdit(); if(_layers.SelectedIndex<0) throw new InvalidOperationException("请先选择图层。");
        int i=_layers.SelectedIndex;
        _layers.BeginRename(name=> { PrepareEdit(); _document.RenameLayer(i,name); Refresh(i); });
    }
    private void DeleteSelected()
    {
        var ids=_layers.SelectedIds;
        if(ids.Length==0) throw new InvalidOperationException("请先选择要删除的图层。");
        PrepareEdit();
        _document.DeleteLayersById(ids);
        Refresh(-1); _layers.FocusSelection();
        _status.Text="XYV · 已删除选中图层，可撤销。";
    }
    private void MoveSelected(int delta)=>Selected(i=>
    {
        var id=_document.Tree[i].Id;
        _document.MoveLayer(i,_document.SiblingTarget(i,delta)); return _document.IndexOf(id);
    });
    private void GroupSelected()
    {
        PrepareSourceEdit();
        if (_animationMode) PauseAnimation();
        var indices = _layers.SelectedIndices;
        Refresh(_document.GroupLayers(indices));
        if (_animationMode) EnterAnimation(false);
    }
    private void UngroupSelected()=>Selected(i=>_document.Ungroup(i));
    private void ToggleSelectedVisibility() => SetSelectedLayerVisibility(!_layers.SelectedIndices.Any(i => _document.Tree[i].Visible));
    private void AlignSelected(bool horizontal,bool center)
    {
        PrepareEdit(); var indices=_layers.SelectedIndices; _document.AlignLayers(indices,horizontal,center); Refresh(_layers.SelectedIndex);
    }
}