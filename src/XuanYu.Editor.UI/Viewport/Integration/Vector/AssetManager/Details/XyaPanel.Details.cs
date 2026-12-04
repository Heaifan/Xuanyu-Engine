using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Right;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyaPanel
{
    private void ShowEmptyDetails()
    {
        var body=new StackPanel { Spacing=10,Margin=new Thickness(16),VerticalAlignment=VerticalAlignment.Center };
        body.Children.Add(new ToolBrandIcon(1) { Width=58,Height=66,HorizontalAlignment=HorizontalAlignment.Center });
        body.Children.Add(DetailNote("尚未选择资产",true));
        body.Children.Add(DetailNote("从左侧选择资源目录，再从资产列表选择图形查看详情。"));
        _detailHost.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        _detailHost.VerticalContentAlignment=VerticalAlignment.Stretch; _detailHost.Content=body;
    }
    private void ShowAssetDetails(string path)
    {
        string folder=_library.FolderOf(path);
        string kind=VectorAssetLibrary.FolderKind(folder) switch
        { SymbolDocumentKind.Primitive=>"单一符号",SymbolDocumentKind.Composite=>"复合符号",_=>"未分类图形" };
        var body=EditorInspectorStyles.CreateBody();
        body.Children.Add(new RightObjectHeader(new RightInspectorSnapshot(Path.GetFileNameWithoutExtension(path),kind,"SVG","Types/image",[]),
            (key,size)=>LeftSvgIcon.Create(key,size)));
        try
        {
            var doc=new XyvDocument(XyvNativeScene.Compile); _library.OpenAsset(path,doc);
            body.Children.Add(new Border { Margin=new Thickness(8,4),Height=148,Background=EditorTheme.PanelBg,
                BorderBrush=EditorTheme.Border,BorderThickness=new Thickness(1),CornerRadius=EditorControlStyles.Radius,
                Child=new XyvThumbnail(doc.Visual as XyvNativeScene) });
        }
        catch(Exception ex) { body.Children.Add(DetailNote($"无法预览：{ex.Message}")); }
        var actions=new StackPanel { Margin=new Thickness(8,2,8,8),Spacing=6 };
        actions.Children.Add(DetailButton("打开 XYV 编辑",()=>_open(path),true));
        actions.Children.Add(DetailButton("在资源树定位",()=>LocateAssetInTree(path)));
        var row=new Grid { ColumnDefinitions=new("*,6,*") };
        row.Children.Add(DetailButton("重命名",RenameAsset));
        var move=DetailButton("移动",MoveAsset); SetColumn(move,2); row.Children.Add(move); actions.Children.Add(row);
        body.Children.Add(actions);
        var basic=new RightPropertyGroup("基本信息"); basic.AddText("类型",kind); basic.AddText("格式","SVG");
        basic.AddText("资源目录",VectorAssetLibrary.FolderLabel(folder)); basic.AddText("文件大小",$"{new FileInfo(path).Length:N0} B");
        body.Children.Add(basic);
        var refs=new RightPropertyGroup("资源引用");
        try
        {
            Guid id=_library.GetOrCreateId(path); var report=_project!.InspectReferences();
            int incoming=report.References.Count(r=>r.TargetId==id || r.TargetPath==path);
            refs.AddText("已保存引用",incoming.ToString()); refs.AddText("打开的引用",_inUse(id)?"存在":"未发现");
            if(report.Issues.Count>0) refs.AddControl(DetailNote($"项目引用报告存在 {report.Issues.Count} 项异常，结果可能不完整。"));
            var identity=new TextBox { Text=id.ToString("D"),IsReadOnly=true,Margin=new Thickness(8,3),FontSize=11 };
            ToolTip.SetTip(identity,"资源 GUID · 可选中复制"); refs.AddSubheading("资源 ID"); refs.AddControl(identity);
        }
        catch(Exception ex) { refs.AddControl(DetailNote($"引用读取失败：{ex.Message}")); }
        body.Children.Add(refs);
        var operations=new RightPropertyGroup("操作"); var delete=DetailButton("删除资产",DeleteAsset);
        delete.Margin=new Thickness(8,4); operations.AddControl(delete);
        operations.AddControl(DetailNote("删除前沿用项目引用保护。")); body.Children.Add(operations);
        _detailHost.Content=EditorInspectorStyles.Scroll(body);
    }
    private Button DetailButton(string text,Action action,bool primary=false)
    {
        var button=new Button { Content=text,HorizontalAlignment=HorizontalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Center };
        TopToolRow.StyleButton(button); if(primary) TopToolRow.Paint(button,true);
        button.Click+=(_,_)=>Run(action); return button;
    }
    private static TextBlock DetailNote(string text,bool title=false)=>new()
    { Text=text,FontSize=title?14:11,FontWeight=title?FontWeight.SemiBold:FontWeight.Normal,
        Foreground=title?EditorTheme.TextMain:EditorTheme.TextSub,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,
        Margin=new Thickness(8,2) };
}