using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private Control BuildLayers()
    {
        var body = new Grid { RowDefinitions = new("26,*") }; Place(body,_layers,1);
        var header = new Grid { ColumnDefinitions = new("*,Auto,Auto,Auto,Auto,Auto,Auto"), Background = EditorTheme.PanelHeaderBg, ColumnSpacing = EditorSpacing.Xs };
        var title = WorkspacePanelHeader.CreateLabel("图层"); title.Margin = new Thickness(EditorSpacing.Md,0,0,0);
        title.Foreground=EditorTheme.TextMain; title.FontWeight=FontWeight.SemiBold; Place(header,title,0);
        var group = IconAction("组合选中图层",EditorIconPaths.Group,GroupSelected);
        var up = IconAction("上移一层",EditorSelectionGlyphs.ArrowUp,()=>MoveSelected(1));
        var down = IconAction("下移一层",EditorSelectionGlyphs.ArrowDown,()=>MoveSelected(-1));
        var delete = IconAction("删除图层",EditorIconPaths.Delete,DeleteSelected);
        var solo = IconAction("隔离选中图层 / 恢复",EditorIconPaths.Isolate,ToggleLayerSolo);
        _soloLayerButton = solo;
        Button[] actions = [group,up,down,delete,solo,BuildLayerOverflow()];
        for (int i=0;i<actions.Length;i++)
        { actions[i].Width=22; Place(header,actions[i],0,i+1); }
        var border = new Border { Child=header, BorderBrush=EditorTheme.Border, BorderThickness=new Thickness(0,0,0,1) };
        WireLayerActions(); Place(body,border,0); return Frame(body);
    }

    private Button BuildLayerOverflow()
    {
        var commands = new StackPanel { Spacing=EditorSpacing.Micro, MinWidth=136 };
        var flyout = new Flyout { Content=commands };
        void Item(string text,Action action)
        {
            var button = new Button { Content=text, HorizontalAlignment=HorizontalAlignment.Stretch };
            StyleButton(button); button.HorizontalAlignment=HorizontalAlignment.Stretch;
            button.Click+=(_,_)=> { flyout.Hide(); Run(action); }; commands.Children.Add(button);
        }
        Item("重命名 (F2)",RenameSelected);
        Item("置于顶层",()=>MoveSelected(int.MaxValue));
        Item("置于底层",()=>MoveSelected(int.MinValue));
        Item("拆组",UngroupSelected);
        Item("显示选中图层",()=>SetSelectedLayerVisibility(true));
        Item("隐藏选中图层",()=>SetSelectedLayerVisibility(false));
        Button more=null!;
        more=IconAction("更多图层操作",EditorIconPaths.More,()=>flyout.ShowAt(more,true));
        return more;
    }
}