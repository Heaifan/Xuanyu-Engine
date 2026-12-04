using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvLayerList : ScrollViewer
{
    private readonly StackPanel _rows=new() { Spacing=0 };
    private readonly Dictionary<int,LeftTreeRow> _items=[];
    private readonly HashSet<Guid> _collapsed=[];
    private readonly HashSet<int> _selected=[];
    private XyvDocument? _document;
    public int SelectedIndex { get; private set; }=-1;
    public IReadOnlyList<int> SelectedIndices => _selected.Order().ToArray();
    public Guid[] SelectedIds
    {
        get
        {
            if (_document is not { } doc) return [];
            var tree=doc.Tree; return SelectedIndices.Select(i => tree[i].Id).ToArray();
        }
    }
    public Guid SelectedId => SelectedIndex<0 || _document is null ? Guid.Empty : _document.Tree[SelectedIndex].Id;
    public event Action? RenameRequested,DeleteRequested,GroupRequested,UngroupRequested,VisibilityRequested;
    public event Action<int>? MoveRequested,SelectionChanged;
    protected override Type StyleKeyOverride=>typeof(ScrollViewer);
    public XyvLayerList()
    {
        Background=EditorTheme.PanelBg; Content=_rows; Focusable=true;
        HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled;
        VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        WireDragGestures();
        AddHandler(KeyDownEvent, OnLayerKeyDown, RoutingStrategies.Tunnel, handledEventsToo:true);
    }
    public void SetLayers(XyvDocument document,int selected)
    {
        if(!ReferenceEquals(document,_document))
        { _collapsed.Clear(); foreach(var group in document.Tree.Where(x=>x.Kind=="g")) _collapsed.Add(group.Id); }
        _document=document; _selected.Clear();
        SelectedIndex=selected>=0 && selected<document.Layers.Count?selected:-1;
        if(SelectedIndex>=0) { _selected.Add(SelectedIndex); Reveal(SelectedIndex); }
        Rebuild(); SelectionChanged?.Invoke(SelectedIndex);
    }
    private void Reveal(int index)
    {
        var tree=_document!.Tree;
        for(int p=tree[index].Parent;p>=0;p=tree[p].Parent) _collapsed.Remove(tree[p].Id);
    }
    public void Select(int index)
    {
        if(index>=0 && index<(_document?.Layers.Count??0))
        { _selected.Clear(); _selected.Add(index); SelectedIndex=index; if(!_items.ContainsKey(index)) { Reveal(index); Rebuild(); } }
        else { _selected.Clear(); SelectedIndex=-1; }
        PaintSelection(); SelectionChanged?.Invoke(SelectedIndex); ScrollToSelection();
    }
    private void ToggleSelection(int index)
    {
        if(!_selected.Add(index)) _selected.Remove(index);
        SelectedIndex=_selected.Contains(index)?index:_selected.Count==0?-1:_selected.Max();
        PaintSelection(); SelectionChanged?.Invoke(SelectedIndex);
    }
    private void PaintSelection()
    {
        foreach(var (i,row) in _items)
        {
            bool selected = _selected.Contains(i); row.Refresh(selected);
            if (row.Parent is Grid grid) grid.Background = selected ? EditorTheme.AccentSoft : EditorTheme.PanelBg;
        }
    }
    public void BeginRename(Action<string> rename) => _items[SelectedIndex].BeginRename(rename);
    public void FocusSelection()
    {
        if (_items.TryGetValue(SelectedIndex, out var row)) row.Focus(); else Focus();
    }
}