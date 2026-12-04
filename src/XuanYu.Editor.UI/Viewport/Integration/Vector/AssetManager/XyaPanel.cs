using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyaPanel : Grid
{
    private readonly VectorAssetLibrary _library;
    private readonly ProjectResources? _project;
    private readonly Func<string,IReadOnlyList<string>>? _builtins;
    private readonly bool _managedPicker;
    private bool Picking => _builtins is not null || _managedPicker;
    private bool ProjectMode => _project is not null && !Picking;
    private const string BuiltinFolder="@builtin";
    private readonly Action<string> _open;
    private readonly Action<SymbolDocumentKind,string> _createSymbol;
    private readonly Func<string,Action,Button> _tile;
    private readonly Func<Guid,bool> _inUse;
    private readonly TreeView _folders = new() { Background=EditorTheme.PanelBg };
    private readonly WrapPanel _assets = new();
    private readonly Dictionary<string,Button> _tiles = [];
    private readonly TextBox _search = new() { PlaceholderText="搜索当前目录资产…" };
    private readonly ComboBox _motionChoice = new() { ItemsSource=new[]{"静态图形","动画资产","全部类型"},SelectedIndex=0,
        HorizontalAlignment=HorizontalAlignment.Stretch };
    private readonly TextBlock _status = new() { FontSize=11, Foreground=EditorTheme.TextSub,
        VerticalAlignment=VerticalAlignment.Center, TextTrimming=TextTrimming.CharacterEllipsis };
    private readonly ContentControl _largePreview=new(), _detailHost=new();
    private readonly TextBlock _selection = new() { Text="尚未选择资产",TextWrapping=TextWrapping.Wrap };
    private readonly TextBlock _directoryCaption=WorkspacePanelHeader.CreateLabel("");
    private string _folder=VectorAssetLibrary.Elements;
    private string? _selected;
    private int _page;
    private const int PageSize=60;
    public XyaPanel(VectorAssetLibrary library,Action<string> open,Func<string,Action,Button> tile,Func<Guid,bool> inUse,
        Action<SymbolDocumentKind,string> createSymbol, Func<string,IReadOnlyList<string>>? builtins=null, bool managedPicker=false,
        ProjectResources? project=null)
    {
        _library=library; _library.EnsureTypedRoots(); _open=open; _tile=tile; _inUse=inUse; _createSymbol=createSymbol; _builtins=builtins;
        _managedPicker=managedPicker; _project=project;
        if(ProjectMode) _folder="";
        else if(Picking && !_managedPicker) _folder=VectorAssetLibrary.Composites;
        BuildAssetLayout();
        _folders.SelectionChanged+=(_,_)=>{ if(!_buildingTree && _folders.SelectedItem is TreeViewItem { Tag:string folder }) Run(()=>SelectFolder(folder)); };
        if(!Picking && !ProjectMode) _folders.ContextMenu=FolderMenu(null);
        _motionChoice.SelectionChanged+=(_,_)=>Run(()=>{ _page=0; RefreshAssets(); });
        _search.TextChanged+=(_,_)=>Run(()=>{ _page=0; RefreshAssets(); });
    }
    private void BuildManagementCommands(Panel commands)
    {
        Add(commands,"新建文件夹",NewFolder,true); Add(commands,"重命名目录",RenameFolder,true); Add(commands,"删除空目录",DeleteFolder,true);
        Add(commands,"新建元素",()=>_createSymbol(SymbolDocumentKind.Primitive,RequireFolder()),true);
        Add(commands,"新建组合",()=>_createSymbol(SymbolDocumentKind.Composite,RequireFolder()),true);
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
        _selected=path;
        if(ProjectMode) ShowAssetDetails(path);
        else
        {
            var preview=_tile(path,()=>_open(path)); preview.IsHitTestVisible=!Picking; _largePreview.Content=preview;
            _selection.Text=_library.Contains(path) ? $"{Path.GetFileNameWithoutExtension(path)}\n{VectorAssetLibrary.FolderLabel(_library.FolderOf(path))}\nGUID：{_library.GetOrCreateId(path)}" : "内置图标";
        }
        foreach (var (key,tile) in _tiles) EditorCollectionStyles.PaintAssetCard(tile,key==path);
    }
}