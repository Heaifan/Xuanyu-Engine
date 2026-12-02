using Avalonia.Controls;
using Avalonia.Platform.Storage;
using XuanYu.Editor.Xyv;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XyaPanel
{
    private void NewFolder()=>Prompt("新建文件夹","",false,(_,name)=>{ _folder=_library.CreateFolder(_folder,name); _page=0; Reload(); });
    private void RenameFolder()
    {
        if(_folder.Length==0 || VectorAssetLibrary.IsTypedRoot(_folder)) throw new InvalidOperationException("不能移动根目录。");
        Prompt("重命名 / 移动目录",Path.GetFileName(_folder),true,(parent,name)=>{ _folder=_library.MoveFolder(_folder,parent,name); _selected=null; _selection.Text="尚未选择资产"; _largePreview.Content=null; Reload(); },Path.GetDirectoryName(_folder)??"");
    }
    private void DeleteFolder()=>Confirm("仅删除空目录，确定？",()=>{ _library.DeleteEmptyFolder(_folder); _folder=Path.GetDirectoryName(_folder)!; Reload(); });
    private void MoveAsset()
    {
        string path=RequireAsset(); Prompt("重命名 / 移动资产",Path.GetFileNameWithoutExtension(path),true,(folder,name)=>
        { string target=_library.Move(path,folder,name); _folder=folder; _page=0; _search.Text=""; Reload(); SelectAsset(target); });
    }
    private void DeleteAsset()
    {
        string path=RequireAsset(); var id=_library.GetOrCreateId(path);
        if(_inUse(id)) throw new InvalidOperationException("当前世界或编辑页仍引用此资产，请先解除绑定。");
        Confirm("永久删除此 SVG？未打开的旧场景可能仍引用它。",()=>{ _library.Delete(path); _selected=null; _selection.Text="尚未选择资产"; _largePreview.Content=null; Reload(); });
    }
    private async Task ImportAsync()
    {
        try
        {
            var files=await TopLevel.GetTopLevel(this)!.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                { Title="导入 SVG 为元素", AllowMultiple=true, FileTypeFilter=[new("SVG") { Patterns=["*.svg"] }] });
            foreach(var file in files)
            {
                string path=file.TryGetLocalPath()??throw new InvalidOperationException("仅支持本地 SVG。");
                var doc=new XyvDocument(XyvNativeScene.Compile); using var stream=File.OpenRead(path); doc.Open(stream);
                string imported=_library.SaveTyped(VectorAssetLibrary.FolderKind(_folder)==SymbolDocumentKind.Primitive?_folder:VectorAssetLibrary.Elements,Path.GetFileNameWithoutExtension(path),doc); _folder=_library.FolderOf(imported);
            }
            Reload();
        }
        catch(Exception ex) { _status.Text=ex.Message; Reload(); _status.Text=ex.Message; }
    }
    private void Prompt(string title,string initial,bool chooseFolder,Action<string,string> apply,string? initialFolder=null)
    {
        var folders=_library.TypedFolders(VectorAssetLibrary.FolderKind(initialFolder??_folder)).ToArray();
        var box=new TextBox { Text=initial,MinWidth=240 };
        var combo=new ComboBox { ItemsSource=folders.Select(VectorAssetLibrary.FolderLabel).ToArray(),SelectedIndex=Math.Max(0,Array.IndexOf(folders.ToArray(),initialFolder??_folder)) };
        var body=new StackPanel { Spacing=4,Children={new TextBlock { Text=title },box} };
        if(chooseFolder) body.Children.Add(combo);
        var error = new TextBlock { MaxWidth = 300, Classes = { EditorFeedbackStyles.ErrorClass }, IsVisible = false }; body.Children.Add(error);
        CenteredEditorDialog dialog = null!;
        var confirm = EditorDialogChrome.ActionButton("确认", () =>
        { try { apply(folders[combo.SelectedIndex],box.Text??""); dialog.Hide(); } catch(Exception ex) { error.Text=ex.Message; error.IsVisible=true; } });
        var cancel = EditorDialogChrome.ActionButton("取消", () => dialog.Hide());
        dialog = new CenteredEditorDialog { Title=title, Content=body, Footer=EditorDialogChrome.Actions(confirm,cancel) };
        dialog.ShowAt(this);
    }
    private void Confirm(string text,Action action)
    {
        var body=new StackPanel { Spacing=4,Children={new TextBlock { Text=text,TextWrapping=Avalonia.Media.TextWrapping.Wrap,MaxWidth=300 }} };
        var error = new TextBlock { MaxWidth = 300, Classes = { EditorFeedbackStyles.ErrorClass }, IsVisible = false }; body.Children.Add(error);
        CenteredEditorDialog dialog = null!;
        var confirm = EditorDialogChrome.ActionButton("确认删除", () =>
        { try { action(); dialog.Hide(); } catch(Exception ex) { error.Text=ex.Message; error.IsVisible=true; } });
        var cancel = EditorDialogChrome.ActionButton("取消", () => dialog.Hide());
        dialog = new CenteredEditorDialog { Title="确认删除", Content=body, Footer=EditorDialogChrome.Actions(confirm,cancel) };
        dialog.ShowAt(this);
    }
    private void SelectFolder(string folder)
    {
        if(_folder==folder) return;
        _folder=folder; _page=0; ClearAssetSelection();
        if(_folders.SelectedItem!=_nodes[folder]) { _buildingTree=true; try { _folders.SelectedItem=_nodes[folder]; } finally { _buildingTree=false; } }
        if(string.IsNullOrEmpty(_search.Text)) RefreshAssets(); else _search.Text="";
    }

    private ContextMenu FolderMenu(string? folder)
    {
        var menu=LeftMenuStyle.Create();
        void Item(string title,string icon,Action action)
        {
            var item=LeftMenuStyle.Item(title,icon);
            item.Click+=(_,_)=>Run(()=>{ if(folder is not null && folder!=_folder) SelectFolder(folder); action(); });
            menu.Items.Add(item);
        }
        Item("新建文件夹","＋",NewFolder);
        if(folder is { Length: > 0 } && !VectorAssetLibrary.IsTypedRoot(folder))
        {
            Item("重命名 / 移动目录","?",RenameFolder);
            Item("删除空目录","×",DeleteFolder);
        }
        menu.Items.Add(LeftMenuStyle.Divider());
        Item("新建元素","＋",()=>_createSymbol(SymbolDocumentKind.Primitive,_folder));
        Item("新建组合","＋",()=>_createSymbol(SymbolDocumentKind.Composite,_folder));
        Item("导入 SVG","",()=>_ = ImportAsync());
        Item("刷新","",Reload);
        return menu;
    }
}