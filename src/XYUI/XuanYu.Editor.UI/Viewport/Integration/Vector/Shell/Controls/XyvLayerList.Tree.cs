using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xyv;
namespace XuanYu.Editor.UI;
internal sealed partial class XyvLayerList
{
    public event Action? LayerCopyRequested,LayerCutRequested,LayerPasteRequested,LayerDuplicateRequested;
    public event Action? ReferenceOpenRequested,ReferenceDetachRequested,ReferenceRefreshRequested;
    public event Action? LayerExportRequested, ReleaseClipRequested, InstanceClipRequested, InstanceUnclipRequested;
    private void Rebuild()
    {
        _rows.Children.Clear(); _items.Clear();
        var doc=_document!; var tree=doc.Tree;
        var children=tree.ToLookup(x=>x.Parent);
        void AddChildren(int parent,bool[] continuation)
        {
            var siblings=children[parent].ToArray();
            for(int i=0;i<siblings.Length;i++)
            {
                var item=siblings[i]; bool last=i==siblings.Length-1;
                var label=item.Label==item.Kind?LayerLabel(item.Kind):item.Label;
                if (doc.ReferenceId(item.Index) is not null) label="↗ "+label;
                var node=new LeftTreeNode(label,item.Kind=="g"?"Nodes/folder":"Types/image") { IsExpanded=!_collapsed.Contains(item.Id) };
                if(children.Contains(item.Index)) node.Children.Add(new LeftTreeNode("","Nodes/file"));
                var thumbnail = new XyvThumbnail(doc.Visual as XyvNativeScene, item.Index, item.Kind) { Width=18,Height=18,IsHitTestVisible=false };
                var row=new LeftTreeRow(node,item.Depth,continuation,last,thumbnail) { Focusable=true };
                row.Opacity=item.Visible?1:.5;
                row.ExpandRequested+=()=>
                {
                    if(!_collapsed.Add(item.Id)) _collapsed.Remove(item.Id);
                    Rebuild();
                    if(SelectedIndex>=0 && !_items.ContainsKey(SelectedIndex)) Select(item.Index);
                };
                row.AddHandler(InputElement.PointerPressedEvent,(_,e)=>
                {
                    var b=e.GetCurrentPoint(row).Properties;
                    if(b.IsRightButtonPressed && !_selected.Contains(item.Index)) Select(item.Index);
                    if(b.IsLeftButtonPressed && e.KeyModifiers.HasFlag(KeyModifiers.Control))
                    { ToggleSelection(item.Index); row.Focus(); e.Handled=true; return; }
                    if(b.IsLeftButtonPressed) BeginLayerDrag(row, item, e);
                },RoutingStrategies.Tunnel);
                row.Click+=(_,_)=> { Select(item.Index); FocusSelection(); };
                row.ContextMenu=CreateMenu(item.Index);
                _items.Add(item.Index,row); _rows.Children.Add(new Border { Child = LayerRow(row,item) });
                if(node.IsExpanded) AddChildren(item.Index,[..continuation,!last]);
            }
        }
        AddChildren(-1,[]); PaintSelection(); }
    private void OnLayerKeyDown(object? sender, KeyEventArgs e)
    {
        if (ShortcutBlocked(e)) return;
        if(_items.Count>0 && e.KeyModifiers == KeyModifiers.None && e.Key is (Key.Up or Key.Down))
        {
            int[] rows=_items.Keys.ToArray();
            int i=Math.Clamp(Array.IndexOf(rows,SelectedIndex)+(e.Key==Key.Up?-1:1),0,rows.Length-1);
            Select(rows[i]); _items[rows[i]].Focus(); e.Handled=true; return;
        }
        if (MatchesShortcut("xyv.solo", e))
        { SoloRequested?.Invoke(); e.Handled = true; return; }
        if(SelectedIndex>=0)
        {
            if(MatchesShortcut("edit.rename", e)) { RenameRequested?.Invoke(); e.Handled=true; return; }
            if(MatchesShortcut("edit.delete", e)) { DeleteRequested?.Invoke(); e.Handled=true; return; }
        }
    }
    private ContextMenu CreateMenu(int index)
    {
        var menu=LeftMenuStyle.Create();
        void Add(string name,Action action)
        {
            var item=LeftMenuStyle.Item(name,"");
            item.Click+=(_,_)=> { if(!_selected.Contains(index)) Select(index); action(); };
            menu.Items.Add(item);
        }
        Add(ShortcutHint("复制", "edit.copy"),()=>LayerCopyRequested?.Invoke()); Add(ShortcutHint("剪切", "edit.cut"),()=>LayerCutRequested?.Invoke());
        Add(ShortcutHint("粘贴", "edit.paste"),()=>LayerPasteRequested?.Invoke()); Add(ShortcutHint("复制副本", "edit.duplicate"),()=>LayerDuplicateRequested?.Invoke());
        Add(ShortcutHint("重命名", "edit.rename"),()=>RenameRequested?.Invoke()); Add("显示/隐藏",()=>VisibilityRequested?.Invoke());
        Add("置于顶层",()=>MoveRequested?.Invoke(int.MaxValue)); Add("置于底层",()=>MoveRequested?.Invoke(int.MinValue));
        Add("上移一层",()=>MoveRequested?.Invoke(1)); Add("下移一层",()=>MoveRequested?.Invoke(-1));
        Add("组合",()=>GroupRequested?.Invoke()); Add("拆组",()=>UngroupRequested?.Invoke());
        if (_document?.ReferenceId(index) is not null)
        {
            Add("打开源资产",()=>ReferenceOpenRequested?.Invoke()); Add("解除引用",()=>ReferenceDetachRequested?.Invoke());
            Add("刷新引用",()=>ReferenceRefreshRequested?.Invoke()); Add("设置裁剪对象",()=>InstanceClipRequested?.Invoke());
            if(_document?.ReferenceClip(index) is not null) Add("解除实例裁剪",()=>InstanceUnclipRequested?.Invoke());
        }
        if (_document?.CanReleaseClip(index) == true) Add("解除所在裁剪约束",()=>ReleaseClipRequested?.Invoke());
        Add("导出为资产",()=>LayerExportRequested?.Invoke());
        Add(ShortcutHint("删除", "edit.delete"),()=>DeleteRequested?.Invoke()); return menu;
    }
    private static string LayerLabel(string kind)=>kind switch
    {
        "rect"=>"矩形","circle"=>"圆形","ellipse"=>"椭圆","line"=>"直线","path"=>"路径",
        "polygon"=>"多边形","polyline"=>"折线","g"=>"编组","use"=>"引用","text"=>"文字",_=>kind
    };
}