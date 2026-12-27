using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly ComboBox _libraryMotionChoice = new() { ItemsSource = new[] { "静态图形", "动画资产", "全部类型" }, SelectedIndex = 2, HorizontalAlignment = HorizontalAlignment.Stretch, FontSize = 11 };
    private string _libraryFolder = VectorAssetLibrary.Elements;
    private int _libraryPage;
    private const int BrowserPageSize = 24;

    private Control BuildLocalLibrary()
    {
        var body = new Grid { RowDefinitions = new("Auto,*,Auto"), Margin = new Thickness(EditorSpacing.Xs,EditorSpacing.Micro) };
        Place(body, _libraryInfo, 0);
        Place(body, new ScrollViewer { Content = _localAssets, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }, 1);
        var footer = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs, HorizontalAlignment = HorizontalAlignment.Center };
        footer.Children.Add(IconAction("上一页", EditorIconPaths.Previous, () => { _libraryPage--; RefreshLibrary(); }));
        footer.Children.Add(IconAction("下一页", EditorIconPaths.Next, () => { _libraryPage++; RefreshLibrary(); }));
        var append = new Button { Content = "追加旧库" }; StyleButton(append); footer.Children.Add(append);
        ToolTip.SetTip(append, "将旧图形库复制到当前项目，保留 GUID。");
        append.Click += async (_,_) => await AppendLegacyLibrary();
        Place(body, footer, 2);
        Run(RefreshLibrary); return body;
    }
    private async Task AppendLegacyLibrary()
    {
        try
        {
            var folders=await TopLevel.GetTopLevel(this)!.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title="选择待追加的旧图形库根目录",AllowMultiple=false });
            if(folders.Count==0) return;
            var resources=_projectResources??throw new InvalidOperationException("请先打开项目。");
            string path=folders[0].TryGetLocalPath()??throw new InvalidOperationException("仅支持本地目录。");
            int count=resources.AppendStarterResources(path);
            _libraryPage=0; RefreshAssetViews(); _status.Text=$"[XYA/追加] 已追加 {count} 项旧图形资源";
        }
        catch(Exception ex) { _status.Text=ex.Message; }
    }
    private void RefreshLibrary() => RefreshLibrary(false);
    private void RefreshLibrary(bool selectPage)
    {
        if (_graphicsDock is { ShowingThumbnails: false }) return;
        _localAssets.Children.Clear();
        if (_projectResources is null) { _libraryInfo.Text = "尚未打开项目"; return; }
        var library = _sharedLibrary;
        string? folder = SelectedGraphicsFolder();
        bool searching = !string.IsNullOrWhiteSpace(_graphicsTree?.GraphicSearch);
        IReadOnlyList<string> entries = searching || folder == "" ? library.Search("") :
            folder is null ? [] : library.BrowseProjectFolder(folder);
        if (_graphicsTree is { } tree) entries = entries.Where(tree.GraphicPathVisible).ToArray();
        else entries = library.FilterByMotion(entries, _libraryMotionChoice.SelectedIndex switch { 0 => false, 1 => true, _ => (bool?)null });
        if (selectPage && _graphicsTree?.SelectedNode is { IsDirectory: false } selected)
        { int index = Array.IndexOf(entries.ToArray(), selected.Path); if (index >= 0) _libraryPage = index / BrowserPageSize; }
        int pages = Math.Max(1,(entries.Count+BrowserPageSize-1)/BrowserPageSize);
        _libraryPage = Math.Clamp(_libraryPage,0,pages-1);
        string label = searching ? "搜索结果" : folder is null ? "请选择图形目录" : folder.Length == 0 ? "全部图形" : VectorAssetLibrary.FolderLabel(folder);
        _libraryInfo.Text = $"{label} · {entries.Count} 项 · {_libraryPage+1}/{pages}";
        ToolTip.SetTip(_libraryInfo, label);
        foreach (string path in entries.Skip(_libraryPage*BrowserPageSize).Take(BrowserPageSize))
            _localAssets.Children.Add(AssetTile(path, 92, () => OpenLibraryAsset(path)));
        if (entries.Count == 0) _localAssets.Children.Add(Hint("暂无匹配资产"));
    }
    private string? SelectedGraphicsFolder()
    {
        if (_graphicsTree?.SelectedNode is not { } node) return _graphicsTree is null ?
            VectorAssetLibrary.FolderKind(_libraryFolder) == _libraryKind ? _libraryFolder : VectorAssetLibrary.RootFor(_libraryKind) : "";
        return _sharedLibrary.ProjectBrowseFolder(_projectResources!.Project.RootPath,node.Path,node.IsDirectory);
    }
}