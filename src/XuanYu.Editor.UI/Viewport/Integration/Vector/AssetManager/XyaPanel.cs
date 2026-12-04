using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyaPanel : Grid
{
    private readonly VectorAssetLibrary _library;
    private readonly Func<string,IReadOnlyList<string>>? _builtins;
    private readonly bool _managedPicker;
    private bool Picking => _builtins is not null || _managedPicker;
    private const string BuiltinFolder="@builtin";
    private readonly Action<string> _open;
    private readonly Action<SymbolDocumentKind,string> _createSymbol;
    private readonly Func<string,Action,Button> _tile;
    private readonly Func<Guid,bool> _inUse;
    private readonly TreeView _folders = new() { Background=EditorTheme.PanelBg };
    private readonly WrapPanel _assets = new();
    private readonly Dictionary<string,Button> _tiles = [];
    private readonly TextBox _search = new() { PlaceholderText="搜索当前库资产…" };
    private readonly ComboBox _motionChoice = new() { ItemsSource=new[]{"静态图形","动画资产","全部类型"},SelectedIndex=0,
        HorizontalAlignment=HorizontalAlignment.Stretch };
    private readonly TextBlock _status = new() { FontSize=11, Foreground=EditorTheme.TextSub,
        VerticalAlignment=VerticalAlignment.Center, TextTrimming=TextTrimming.CharacterEllipsis };
    private readonly ContentControl _largePreview=new();
    private readonly TextBlock _selection = new() { Text="尚未选择资产",TextWrapping=TextWrapping.Wrap };
    private string _folder=VectorAssetLibrary.Elements;
    private string? _selected;
    private int _page;
    private const int PageSize=60;
    public XyaPanel(VectorAssetLibrary library,Action<string> open,Func<string,Action,Button> tile,Func<Guid,bool> inUse,
        Action<SymbolDocumentKind,string> createSymbol, Func<string,IReadOnlyList<string>>? builtins=null, bool managedPicker=false)
    {
        _library=library; _library.EnsureTypedRoots(); _open=open; _tile=tile; _inUse=inUse; _createSymbol=createSymbol; _builtins=builtins;
        _managedPicker=managedPicker;
        if(Picking && !_managedPicker) _folder=VectorAssetLibrary.Composites;
        ColumnDefinitions=new(Picking?"160,6,*,6,168":"200,6,*,6,220"); RowDefinitions=new($"Auto,*,{EditorContainerStyles.StatusHeight}");
        var commands=new WrapPanel { Margin=new Thickness(4),Background=EditorTheme.PanelHeaderBg };
        if(!Picking) BuildManagementCommands(commands);
        Add(commands,"刷新",Reload,true);
        SetColumnSpan(commands,5); Children.Add(commands);
        PlaceAssetPanel(AssetSection("资产目录",_folders),1,0);
        var center=new Grid { RowDefinitions=new("Auto,*,Auto"), Margin=new Thickness(6) };
        var filters=new Grid { ColumnDefinitions=new("124,4,*") };
        filters.Children.Add(_motionChoice); SetColumn(_search,2); filters.Children.Add(_search); center.Children.Add(filters);
        var list=new ScrollViewer { Content=_assets, HorizontalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled }; SetRow(list,1); center.Children.Add(list);
        var pages=new StackPanel { Orientation=Orientation.Vertical,Spacing=2 };
        pages.Children.Add(new ScrollViewer { Content=_pagination,
            HorizontalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
        pages.Children.Add(_pageInfo); SetRow(pages,2); center.Children.Add(pages); PlaceAssetPanel(AssetSection("资产列表",center),1,2);
        var right=new StackPanel { Spacing=6,Margin=new Thickness(8) };
        right.Children.Add(_largePreview); right.Children.Add(_selection);
        var actions=new WrapPanel();
        if(!Picking) { Add(actions,"打开编辑",()=>_open(RequireAsset())); Add(actions,"重命名 / 移动",MoveAsset); Add(actions,"删除资产",DeleteAsset); }
        right.Children.Add(actions);
        PlaceAssetPanel(AssetSection("资产详情",new ScrollViewer { Content=right }),1,4);
        var statusBar=new Border { Child=_status, Background=EditorTheme.PanelHeaderBg, BorderBrush=EditorTheme.Border,
            BorderThickness=new Thickness(0,1,0,0), Padding=new Thickness(8,0) };
        SetRow(statusBar,2); SetColumnSpan(statusBar,5); Children.Add(statusBar);
        _status.PropertyChanged+=(_,e)=>{ if(e.Property==TextBlock.TextProperty) ToolTip.SetTip(_status,_status.Text); };
        _folders.SelectionChanged+=(_,_)=>{ if(!_buildingTree && _folders.SelectedItem is TreeViewItem { Tag:string folder }) Run(()=>SelectFolder(folder)); };
        if(!Picking) _folders.ContextMenu=FolderMenu(null);
        _motionChoice.SelectionChanged+=(_,_)=>Run(()=>{ _page=0; RefreshAssets(); });
        _search.TextChanged+=(_,_)=>Run(()=>{ _page=0; RefreshAssets(); });
    }
    private void BuildManagementCommands(Panel commands)
    {
        Add(commands,"新建文件夹",NewFolder,true); Add(commands,"重命名目录",RenameFolder,true); Add(commands,"删除空目录",DeleteFolder,true);
        Add(commands,"新建元素",()=>_createSymbol(SymbolDocumentKind.Primitive,_folder),true);
        Add(commands,"新建组合",()=>_createSymbol(SymbolDocumentKind.Composite,_folder),true);
        Add(commands,"导入 SVG",()=>_ = ImportAsync(),true);
    }
    private static Control AssetSection(string title,Control content) => EditorContainerLayout.Section(title,content);
    private void PlaceAssetPanel(Control item,int row,int column) { SetRow(item,row); SetColumn(item,column); Children.Add(item); }
    private void Add(Panel panel,string name,Action action,bool command=false)
    {
        var button=new Button { Content=name };
        if(command) { TopToolRow.ConfigureCompactTool(button,name); button.Margin=new Thickness(0,0,4,0); }
        else TopToolRow.StyleButton(button);
        button.Click+=(_,_)=>Run(action); panel.Children.Add(button);
    }
    private void Run(Action action) { try { action(); } catch(Exception ex) { _status.Text=ex.Message; } }
    private string RequireAsset()=>_selected is { } path && File.Exists(path)?path:throw new InvalidOperationException("请选择资产。");
    private void SelectAsset(string path)
    {
        _selected=path; var preview=_tile(path,()=>_open(path));
        preview.IsHitTestVisible=!Picking; _largePreview.Content=preview;
        _selection.Text=_library.Contains(path) ? $"{Path.GetFileNameWithoutExtension(path)}\n{VectorAssetLibrary.FolderLabel(_library.FolderOf(path))}\nGUID：{_library.GetOrCreateId(path)}" : "内置图标";
        foreach (var (key, tile) in _tiles)
            EditorCollectionStyles.PaintAssetCard(tile, key == path);
    }
}