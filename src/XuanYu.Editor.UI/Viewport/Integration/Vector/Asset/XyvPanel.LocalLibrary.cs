using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly VectorAssetLibrary _sharedLibrary = VectorAssetLibrary.ForProject(Environment.CurrentDirectory);
    private VectorAssetLibrary? _externalLibrary;
    private SymbolDocumentKind _libraryKind = SymbolDocumentKind.Primitive;
    private VectorAssetLibrary ActiveLibrary => _externalLibrary ?? _sharedLibrary;
    private readonly WrapPanel _localAssets = new();
    private readonly TextBox _assetSearch = new() { PlaceholderText = "搜索 SVG 资产…" };
    private readonly TextBlock _libraryInfo = new() { FontSize = 11, TextWrapping = TextWrapping.Wrap };
    private sealed record AssetPageBinding(Guid Id, VectorExportRange Range, string Padding, string Custom, SymbolDocumentKind? Kind = null);
    private readonly Dictionary<XyvDocument, AssetPageBinding> _assetPages = [];
    private void OpenLibraryAsset(string path)
    {
        PrepareSourceEdit(); var document = NewDocument(); ReadLibraryDocument(path,document);
        OpenPage(document, Path.GetFileNameWithoutExtension(path));
        if (_sharedLibrary.Contains(path))
        {
            _assetPages[document] = new(_sharedLibrary.GetOrCreateId(path),VectorExportRange.Canvas,"0","");
            _symbolFolders[document]=_sharedLibrary.FolderOf(path);
        }
    }
    private void SaveManagedAsset()
    {
        PrepareSourceEdit();
        if (!_assetPages.TryGetValue(_document,out var binding)) { ShowExport(); return; }
        string path = _sharedLibrary.Find(binding.Id) ?? throw new InvalidOperationException("原资产已删除，请另存为。");
        RefreshCompositeReferences();
        var source=binding.Kind is { } kind ? _document.WithAssetKind(kind) : _document;
        var output=BuildExport(source,VectorExportKind.Original,"0",binding.Range,binding.Padding,binding.Custom);
        _sharedLibrary.Update(path,output); RefreshLibrary();
        _status.Text = $"已保存资产：{path}（世界已绑定实例需重新绑定或重启）";
    }
    private Button AssetTile(string path, double size, Action open)
    {
        var label = new TextBlock { Text=Path.GetFileNameWithoutExtension(path), FontSize=11, TextTrimming=TextTrimming.CharacterEllipsis };
        var body = new StackPanel { Spacing=3, Width=size-12 }; label.TextAlignment=TextAlignment.Center; body.Children.Add(label);
        try
        {
            var document=NewDocument(); ReadLibraryDocument(path,document);
            body.Children.Insert(0,new XyvThumbnail(document.Visual as XyvNativeScene) { Width=size-12,Height=size*.68,HorizontalAlignment=HorizontalAlignment.Center });
            
            if(document.Animations.Count>0) label.Text="▶ "+label.Text;
        }
        catch(Exception error) { label.Text += "（不可预览）"; ToolTip.SetTip(label,error.Message); }
        var button=new Button { Content=body,Width=size,Height=size*.68+42,Margin=new Thickness(2),Padding=new Thickness(4),
            Background=EditorTheme.PanelBg,BorderBrush=EditorTheme.Border,BorderThickness=new Thickness(1),
            CornerRadius=new CornerRadius(4),HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center };
        if(size>100 && _sharedLibrary.Contains(path)) body.Children.Add(new TextBlock { Text=VectorAssetLibrary.FolderLabel(_sharedLibrary.FolderOf(path)),FontSize=10,Foreground=EditorTheme.TextSub,TextAlignment=TextAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis });
        button.Click+=(_,_)=>Run(open); ToolTip.SetTip(button,path);
        if (_sharedLibrary.Contains(path)) { AttachAssetMenu(button,path); WireAssetDrag(button,path); }
        return button;
    }
}