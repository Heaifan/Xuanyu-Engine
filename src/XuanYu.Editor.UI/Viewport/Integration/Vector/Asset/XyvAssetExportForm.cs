using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed class XyvAssetExportForm
{
    private readonly VectorAssetLibrary _library;
    private readonly string _folderHint;
    private IReadOnlyList<string> _folders=[];
    private readonly ComboBox _scope, _target, _folder, _symbol, _kind, _range;
    private readonly ContentControl _preview=new() { Height=72 };
    private readonly Control _secondsRow, _padRow, _customRow, _folderRow;
    private bool _animated;
    public event Action? ScopeChanged;
    public StackPanel Body { get; } = new() { Width=420, Spacing=5 };
    public StackPanel Footer { get; } = new() { Orientation=Orientation.Horizontal, Spacing=6, HorizontalAlignment=HorizontalAlignment.Right };
    public TextBox Name { get; }
    public TextBox Seconds { get; }
    public TextBox Padding { get; } = new() { Text="5" };
    public TextBox Custom { get; } = new();
    public TextBlock Error { get; } = new() { FontSize=11, Foreground=Brushes.IndianRed, TextWrapping=TextWrapping.Wrap };
    public Button Confirm { get; } = new() { Content="确认导出" };
    public Button Cancel { get; } = new() { Content="取消" };
    public SymbolDocumentKind AssetKind { get; private set; }
    public VectorExportKind Mode => _kind.SelectedIndex==1?VectorExportKind.CurrentFrame:VectorExportKind.Original;
    public VectorExportRange Range => (VectorExportRange)_range.SelectedIndex;
    public bool External => _target.SelectedIndex==1;
    public int Scope => _scope.SelectedIndex;
    public string FolderPath => _folders[_folder.SelectedIndex];

    public XyvAssetExportForm(XyvDocument doc,string pageName,bool selectionOnly,VectorAssetLibrary library,string folder,double time,bool hasSelection)
    {
        _library=library; _folderHint=folder;
        Name=new TextBox { Text=pageName+(selectionOnly?"-选中图层":"") };
        _scope=Choice(hasSelection?["整个文档","全部可见图层","选中图层"]:["整个文档","全部可见图层"],selectionOnly?2:0);
        _target=Choice(["共享资产库","外部 SVG"]); _folder=Choice([]); _symbol=Choice([]); _kind=Choice([]);
        _range=Choice(["自动裁切","保留画布","自定义范围"]);
        Seconds=new TextBox { Text=FormattableString.Invariant($"{time:0.###}") };
        Body.Children.Add(Field("资产名称",Name)); Body.Children.Add(Field("导出对象",_scope)); Body.Children.Add(Field("导出目标",_target));
        _folderRow=Field("资产分类",_folder); Body.Children.Add(_folderRow);
        Body.Children.Add(Field("资产类型",_symbol)); Body.Children.Add(Field("SVG 内容",_kind));
        _secondsRow=Field("静态帧时间（秒）",Seconds); Body.Children.Add(_secondsRow);
        Body.Children.Add(Field("导出范围",_range));
        _padRow=Field("裁切边距（%）",Padding); _customRow=Field("X Y 宽 高",Custom);
        Body.Children.Add(_padRow); Body.Children.Add(_customRow); Body.Children.Add(Field("对象预览",_preview)); Body.Children.Add(Error);
        _scope.SelectionChanged+=(_,_)=>ScopeChanged?.Invoke();
        _target.SelectionChanged+=(_,_)=>UpdateRows(); _range.SelectionChanged+=(_,_)=>UpdateRows();
        _kind.SelectionChanged+=(_,_)=>{ _range.SelectedIndex=_animated&&Mode==VectorExportKind.Original?1:0; UpdateRows(); };
        UpdateDocument(doc);
        TopToolRow.StyleButton(Cancel); TopToolRow.StyleButton(Confirm); TopToolRow.Paint(Confirm,true);
        Cancel.MinWidth=72; Confirm.MinWidth=94; Footer.Children.Add(Cancel); Footer.Children.Add(Confirm);
    }
    public void UpdateDocument(XyvDocument doc)
    {
        _animated=doc.Animations.Count>0;
        AssetKind=doc.ReferenceIds.Count>0 || doc.SymbolKind==SymbolDocumentKind.Composite?SymbolDocumentKind.Composite:SymbolDocumentKind.Primitive;
        _folders=_library.TypedFolders(AssetKind);
        _folder.ItemsSource=_folders.Select(VectorAssetLibrary.FolderLabel).ToArray();
        _folder.SelectedIndex=Math.Max(0,Array.IndexOf(_folders.ToArray(),_folderHint));
        _symbol.ItemsSource=new[]{AssetKind==SymbolDocumentKind.Composite?"组合":"元素"}; _symbol.SelectedIndex=0;
        _kind.ItemsSource=_animated?new[]{"完整动画 SVG","指定帧静态 SVG"}:new[]{"静态 SVG"}; _kind.SelectedIndex=0;
        _range.SelectedIndex=_animated?1:0;
        var b=doc.ViewBox; Custom.Text=FormattableString.Invariant($"{b.X} {b.Y} {b.Width} {b.Height}");
        _preview.Content=doc.Visual is XyvNativeScene scene?new XyvThumbnail(scene) { Width=112,Height=72 }:null;
        UpdateRows();
    }
    private void UpdateRows()
    {
        _folderRow.IsVisible=!External; _secondsRow.IsVisible=_animated&&Mode==VectorExportKind.CurrentFrame;
        _padRow.IsVisible=Range==VectorExportRange.Auto; _customRow.IsVisible=Range==VectorExportRange.Custom;
    }
    private static ComboBox Choice(string[] items,int selected=0) => new()
    { ItemsSource=items,SelectedIndex=items.Length==0?-1:selected,HorizontalAlignment=HorizontalAlignment.Stretch };
    private static Control Field(string label,Control input)
    {
        var row=new Grid { ColumnDefinitions=new("118,*") };
        row.Children.Add(new TextBlock { Text=label,FontSize=12,Foreground=EditorTheme.TextSub,VerticalAlignment=VerticalAlignment.Center });
        input.HorizontalAlignment=HorizontalAlignment.Stretch; Grid.SetColumn(input,1); row.Children.Add(input); return row;
    }
}