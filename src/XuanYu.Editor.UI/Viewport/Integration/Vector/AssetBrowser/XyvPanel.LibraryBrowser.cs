using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly Button _elementsTab=new() { Content="元素库" },_compositesTab=new() { Content="组合库" },_externalTab=new() { Content="外部" };
    private readonly ComboBox _libraryFolderChoice=new() { HorizontalAlignment=HorizontalAlignment.Stretch,FontSize=11 };
    private readonly ComboBox _libraryMotionChoice=new() { ItemsSource=new[]{"静态图形","动画资产","全部类型"},
        SelectedIndex=0,HorizontalAlignment=HorizontalAlignment.Stretch,FontSize=11 };
    private string _libraryFolder=VectorAssetLibrary.Elements;
    private string[] _browserFolders=[];
    private bool _updatingFolders;
    private int _libraryPage;
    private const int BrowserPageSize=24;

    private Control BuildLocalLibrary()
    {
        var group=Group("共享矢量资产库");
        var body=new StackPanel { Spacing=4,Margin=new Thickness(5,3) };
        var tabs=new Grid { ColumnDefinitions=new("*,*,*") };
        Button[] buttons=[_elementsTab,_compositesTab,_externalTab];
        for(int i=0;i<buttons.Length;i++) { StyleButton(buttons[i]); buttons[i].HorizontalAlignment=HorizontalAlignment.Stretch; Grid.SetColumn(buttons[i],i); tabs.Children.Add(buttons[i]); }
        _elementsTab.Click+=(_,_)=>Run(()=>SwitchLibrary(SymbolDocumentKind.Primitive));
        _compositesTab.Click+=(_,_)=>Run(()=>SwitchLibrary(SymbolDocumentKind.Composite));
        _externalTab.Click+=async (_,_)=>await ChooseLibrary();
        body.Children.Add(tabs); body.Children.Add(_libraryMotionChoice); body.Children.Add(_libraryFolderChoice); body.Children.Add(_assetSearch);
        var tools=new StackPanel { Orientation=Orientation.Horizontal,Spacing=3 };
        Add(tools,"XYA",ShowAssetManager); Add(tools,"刷新",RefreshLibrary); body.Children.Add(tools);
        body.Children.Add(_libraryInfo); body.Children.Add(_localAssets);
        var pages=new StackPanel { Orientation=Orientation.Horizontal,Spacing=4,HorizontalAlignment=HorizontalAlignment.Center };
        Add(pages,"‹",()=>{ _libraryPage--; RefreshLibrary(); }); Add(pages,"›",()=>{ _libraryPage++; RefreshLibrary(); }); body.Children.Add(pages);
        _libraryMotionChoice.SelectionChanged+=(_,_)=>Run(()=>{ _libraryPage=0; RefreshLibrary(); });
        _assetSearch.TextChanged+=(_,_)=>Run(()=>{ _libraryPage=0; RefreshLibrary(); });
        _libraryFolderChoice.SelectionChanged+=(_,_)=>{ if(!_updatingFolders && _libraryFolderChoice.SelectedIndex>=0) Run(()=>{ _libraryFolder=_browserFolders[_libraryFolderChoice.SelectedIndex]; _libraryPage=0; RefreshLibrary(); }); };
        group.AddControl(body); Run(RefreshLibrary); group.SetExpanded(true); return group;
    }
    private void SwitchLibrary(SymbolDocumentKind kind)
    {
        _externalLibrary=null; _libraryKind=kind; _libraryFolder=VectorAssetLibrary.RootFor(kind); _libraryPage=0; RefreshLibrary();
    }
    private async Task ChooseLibrary()
    {
        try
        {
            var folders=await TopLevel.GetTopLevel(this)!.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title="选择外部矢量资产目录",AllowMultiple=false });
            if(folders.Count==0) return;
            _externalLibrary=new VectorAssetLibrary(folders[0].TryGetLocalPath()??throw new InvalidOperationException("仅支持本地目录。"));
            _libraryPage=0; RefreshLibrary();
        }
        catch(Exception ex) { _status.Text=ex.Message; }
    }
    private void RefreshLibrary()
    {
        bool external=_externalLibrary is not null;
        TopToolRow.Paint(_elementsTab,!external&&_libraryKind==SymbolDocumentKind.Primitive);
        TopToolRow.Paint(_compositesTab,!external&&_libraryKind==SymbolDocumentKind.Composite); TopToolRow.Paint(_externalTab,external);
        _libraryFolderChoice.IsVisible=!external;
        if(!external) RefreshBrowserFolders();
        string term=_assetSearch.Text??"";
        var entries=external?ActiveLibrary.Search(term):_sharedLibrary.BrowseFolder(_libraryFolder,term);
        entries=ActiveLibrary.FilterByMotion(entries,_libraryMotionChoice.SelectedIndex switch { 0=>false,1=>true,_=>(bool?)null },!external);
        int pages=Math.Max(1,(entries.Count+BrowserPageSize-1)/BrowserPageSize); _libraryPage=Math.Clamp(_libraryPage,0,pages-1);
        _libraryInfo.Text=$"{entries.Count} 项 · {_libraryPage+1}/{pages} 页";
        ToolTip.SetTip(_libraryInfo,ActiveLibrary.DirectoryPath); _localAssets.Children.Clear();
        foreach(string path in entries.Skip(_libraryPage*BrowserPageSize).Take(BrowserPageSize)) _localAssets.Children.Add(AssetTile(path,92,()=>OpenLibraryAsset(path)));
        if (entries.Count == 0)
            _localAssets.Children.Add(new TextBlock { Text = "暂无匹配资产",
                Classes = { EditorFeedbackStyles.EmptyClass } });
    }
    private void RefreshBrowserFolders()
    {
        var folders=_sharedLibrary.TypedFolders(_libraryKind).ToArray();
        if(!folders.Contains(_libraryFolder)) { _libraryFolder=VectorAssetLibrary.RootFor(_libraryKind); _libraryPage=0; }
        if(_browserFolders.SequenceEqual(folders) && _libraryFolderChoice.SelectedIndex==Array.IndexOf(folders,_libraryFolder)) return;
        _updatingFolders=true;
        try { _browserFolders=folders; _libraryFolderChoice.ItemsSource=folders.Select(VectorAssetLibrary.FolderLabel).ToArray(); _libraryFolderChoice.SelectedIndex=Array.IndexOf(folders,_libraryFolder); }
        finally { _updatingFolders=false; }
    }
}