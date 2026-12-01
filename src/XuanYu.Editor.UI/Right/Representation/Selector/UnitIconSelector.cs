using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Preview;

namespace XuanYu.Editor.UI.Right;

internal sealed class UnitIconSelector
{
    private readonly PreviewScene _scene;
    private readonly Action<string> _choose;
    private readonly string? _selected;
    private CenteredEditorDialog? _dialog;
    public UnitIconSelector(PreviewScene scene,string? selected,Action<string> choose)
    { _scene=scene; _selected=selected; _choose=choose; }

    public void Show(Button target)
    {
        var owner=TopLevel.GetTopLevel(target) as Window ?? throw new InvalidOperationException("找不到主窗口。");
        var panel=new XyaPanel(_scene.ManagedAssetLibrary,Choose,Tile,_=>false,(_,_)=>{},
            query=>_scene.UnitIcons.Search("陆军",query).Select(e=>e.SourcePath).ToArray())
        {
            Width=Math.Max(400,Math.Min(790,owner.ClientSize.Width*.65-32)),
            Height=Math.Max(200,Math.Min(460,owner.ClientSize.Height*.68-100))
        };
        panel.Reload(); panel.RestorePickerSelection(_selected);
        var footer=new StackPanel { Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Spacing=6 };
        var cancel=new Button { Content="取消" }; var confirm=new Button { Content="确认选择" };
        TopToolRow.StyleButton(cancel); TopToolRow.StyleButton(confirm);
        cancel.Click+=(_,_)=>_dialog?.Hide(); confirm.Click+=(_,_)=>panel.ConfirmSelection();
        footer.Children.Add(cancel); footer.Children.Add(confirm);
        _dialog=new CenteredEditorDialog { Title="XYA · 选择单位图标",Content=panel,Footer=footer };
        _dialog.ShowAt(target);
    }
    private void Choose(string path)
    {
        _scene.ResolveSymbolPreview(path);
        _choose(path); _dialog?.Hide();
    }
    private Button Tile(string path,Action select)
    {
        var label=new TextBlock { Text=_scene.UnitIcons.NameFor(path),FontSize=11,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap };
        var body=new StackPanel { Spacing=3,Children={label} };
        var button=new Button { Width=124,Height=118,Padding=new Thickness(3),Margin=new Thickness(2),
            Content=body,Background=EditorTheme.PanelBg,BorderBrush=EditorTheme.Border,BorderThickness=new Thickness(1),
            CornerRadius=new CornerRadius(4),HorizontalContentAlignment=HorizontalAlignment.Center };
        try
        {
            var mesh=_scene.ResolveSymbolPreview(path);
            body.Children.Insert(0,new UnitIconPreview(mesh,80) { HorizontalAlignment=HorizontalAlignment.Center });
            button.Click+=(_,_)=>select(); ToolTip.SetTip(button,path);
        }
        catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or System.Xml.XmlException)
        { label.Text+="\n无法用于世界"; ToolTip.SetTip(button,ex.Message); }
        return button;
    }
}