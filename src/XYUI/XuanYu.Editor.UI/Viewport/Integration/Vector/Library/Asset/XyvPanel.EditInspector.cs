using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Right;
using XuanYu.Editor.Xyv;
using Path = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private RightPropertyGroup? _paintGroup, _transformGroup, _nodeGroup;
    private bool _inspectorHasSelection;
    private void ExpandInspector(int index)
    {
        bool selected=index>=0;
        if(selected && !_inspectorHasSelection)
        { _paintGroup?.SetExpanded(true); _transformGroup?.SetExpanded(true); _nodeGroup?.SetExpanded(true); }
        _inspectorHasSelection=selected;
    }
    private Control BuildEditInspector()
    {
        var group=Group("节点 / 部件 / 对齐"); _nodeGroup=group;
        var actions=new Grid { ColumnDefinitions=new("*,*,*,*,*,*,*"),RowDefinitions=new("25,25") };
        void AddIcon(string label,string path,Action action)
        { int i=actions.Children.Count; Place(actions,IconAction(label,path,action),i/7,i%7); }
        AddIcon("转路径","M2 2 H5 V5 H2 Z M5 5 L12 12 M11 11 H15 V15 H11 Z",ConvertSelectedPath);
        AddIcon("编辑节点",ToolPath(XyvTool.Nodes),()=> { _canvas.SetTool(XyvTool.Nodes); _canvas.Focus(); });
        AddIcon("设置轴心",ToolPath(XyvTool.Pivot),()=> { _canvas.SetTool(XyvTool.Pivot); _canvas.Focus(); });
        AddIcon("左对齐","M2 1 V15 M5 4 H14 V7 H5 Z M5 10 H10 V13 H5 Z",()=>AlignSelected(true,false));
        AddIcon("顶对齐","M1 2 H15 M4 5 V14 H7 V5 Z M10 5 V10 H13 V5 Z",()=>AlignSelected(false,false));
        AddIcon("水平居中","M8 1 V15 M2 4 H14 V7 H2 Z M4 10 H12 V13 H4 Z",()=>AlignSelected(true,true));
        AddIcon("垂直居中","M1 8 H15 M4 2 V14 H7 V2 Z M10 4 V12 H13 V4 Z",()=>AlignSelected(false,true));
        AddIcon("添加节点 (Insert)","M2 13 L13 2 M8 3 V9 M5 6 H11",()=>_canvas.RunNodeKey(Avalonia.Input.Key.Insert));
        AddIcon("删除节点 (Delete)","M2 13 L13 2 M5 6 H11",()=>_canvas.RunNodeKey(Avalonia.Input.Key.Delete));
        AddIcon("平滑节点","M1 13 C5 13 11 3 15 3 M4 8 H12",()=>_canvas.RunAnchorMode(XyvAnchorMode.Smooth));
        AddIcon("直角/尖角节点","M2 13 L8 3 L14 13",()=>_canvas.RunAnchorMode(XyvAnchorMode.Straight));
        AddIcon("自由曲线节点","M1 13 C2 1 10 1 15 12 M5 3 L10 10",()=>_canvas.RunAnchorMode(XyvAnchorMode.Curve));
        AddIcon("仅入侧控制柄","M1 12 C4 2 8 3 8 8 L15 12 M4 3 L8 8",()=>_canvas.RunAnchorMode(XyvAnchorMode.SingleIncoming));
        AddIcon("仅出侧控制柄","M1 12 L8 8 C8 3 12 2 15 12 M8 8 L12 3",()=>_canvas.RunAnchorMode(XyvAnchorMode.SingleOutgoing));
        group.AddControl(actions); group.SetExpanded(false); return group;
    }
    private Button IconAction(string label,string geometry,Action action)
    {
        var icon=new Path { Data=StreamGeometry.Parse(geometry),Width=14,Height=14,
            StrokeThickness=1.4,Stretch=Stretch.Uniform };
        var button=new Button { Content=icon }; StyleButton(button);
        icon.Bind(Path.StrokeProperty, new Avalonia.Data.Binding(nameof(Button.Foreground)) { Source = button });
        button.Padding=new Thickness(1); button.Height=23; button.MinWidth=0; button.MinHeight=0;
        button.Margin=new Thickness(0); button.HorizontalAlignment=HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment=HorizontalAlignment.Center;
        button.VerticalContentAlignment=VerticalAlignment.Center;
        ToolTip.SetTip(button,label); button.Click+=(_,_)=>Run(action); return button;
    }
}