using Avalonia.Controls;
using Avalonia.Platform.Storage;
using XuanYu.Editor.Xyv;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XyaPanel
{
    private void NewFolder()=>Prompt("新建文件夹","",false,(_,name)=>
    { _folder=_library.CreateFolder(RequireFolder(),name); _page=0; ReloadAfterChange(Path.Combine(_library.DirectoryPath,_folder)); });
    private void RenameFolder()
    {
        string folder=RequireFolder();
        if(folder.Length==0 || VectorAssetLibrary.IsTypedRoot(folder)) throw new InvalidOperationException("不能移动根目录。");
        Prompt("重命名 / 移动目录",Path.GetFileName(folder),true,(parent,name)=>
        { _folder=_library.MoveFolder(folder,parent,name); ClearAssetSelection(); ReloadAfterChange(Path.Combine(_library.DirectoryPath,_folder)); },Path.GetDirectoryName(folder)??"");
    }
    private void DeleteFolder()
    {
        string folder=RequireFolder();
        Confirm("仅删除空目录，确定？",()=>{ _library.DeleteEmptyFolder(folder); _folder=Path.GetDirectoryName(folder)??""; ReloadAfterChange(Path.Combine(_library.DirectoryPath,_folder)); });
    }
    private void RenameAsset()=>EditAssetLocation(false);
    private void MoveAsset()=>EditAssetLocation(true);
    private void EditAssetLocation(bool chooseFolder)
    {
        string path=RequireAsset(), source=_library.FolderOf(path);
        Prompt(chooseFolder?"重命名 / 移动资产":"重命名资产",Path.GetFileNameWithoutExtension(path),chooseFolder,(folder,name)=>
        { string target=_library.Move(path,folder,name); _folder=folder; _page=0; _search.Text=""; ReloadAfterChange(target); SelectAsset(target); },source);
    }
    private void DeleteAsset()
    {
        string path=RequireAsset(); var id=_library.GetOrCreateId(path);
        if(_inUse(id)) throw new InvalidOperationException("当前世界或编辑页仍引用此资产，请先解除绑定。");
        Confirm("永久删除此 SVG？",()=>{ _library.Delete(path); ClearAssetSelection(); ReloadAfterChange(Path.GetDirectoryName(path)); });
    }
    private async Task ImportAsync()
    {
        try
        {
            string folder=RequireFolder(); string? imported=null;
            var files=await TopLevel.GetTopLevel(this)!.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                { Title="导入 SVG 为元素",AllowMultiple=true,FileTypeFilter=[new("SVG") { Patterns=["*.svg"] }] });
            foreach(var file in files)
            {
                string path=file.TryGetLocalPath()??throw new InvalidOperationException("仅支持本地 SVG。");
                var doc=new XyvDocument(XyvNativeScene.Compile); using var stream=File.OpenRead(path); doc.Open(stream);
                imported=_library.SaveTyped(VectorAssetLibrary.FolderKind(folder)==SymbolDocumentKind.Primitive?folder:VectorAssetLibrary.Elements,Path.GetFileNameWithoutExtension(path),doc);
            }
            if(imported is not null) { _folder=_library.FolderOf(imported); ReloadAfterChange(imported); }
        }
        catch(Exception ex) { Reload(); _status.Text=ex.Message; }
    }
    private void Prompt(string title,string initial,bool chooseFolder,Action<string,string> apply,string? initialFolder=null)
    {
        string source=initialFolder??RequireFolder(); var kind=VectorAssetLibrary.FolderKind(source);
        var folders=_library.Folders().Where(f=>VectorAssetLibrary.FolderKind(f)==kind).ToArray();
        var box=new TextBox { Text=initial,MinWidth=240 };
        var combo=new ComboBox { ItemsSource=folders.Select(VectorAssetLibrary.FolderLabel).ToArray(),SelectedIndex=Math.Max(0,Array.IndexOf(folders,source)) };
        var body=new StackPanel { Spacing=4,Children={new TextBlock { Text=title },box} };
        if(chooseFolder) body.Children.Add(combo);
        var error=new TextBlock { MaxWidth=300,Classes={EditorFeedbackStyles.ErrorClass},IsVisible=false }; body.Children.Add(error);
        CenteredEditorDialog dialog=null!;
        var confirm=EditorDialogChrome.ActionButton("确认",()=>
        { try { apply(chooseFolder?folders[combo.SelectedIndex]:source,box.Text??""); dialog.Hide(); } catch(Exception ex) { error.Text=ex.Message; error.IsVisible=true; } });
        var cancel=EditorDialogChrome.ActionButton("取消",()=>dialog.Hide());
        dialog=new CenteredEditorDialog { Title=title,Content=body,Footer=EditorDialogChrome.Actions(confirm,cancel) }; dialog.ShowAt(this);
    }
    private void Confirm(string text,Action action)
    {
        var body=new StackPanel { Spacing=4,Children={new TextBlock { Text=text,TextWrapping=Avalonia.Media.TextWrapping.Wrap,MaxWidth=300 }} };
        var error=new TextBlock { MaxWidth=300,Classes={EditorFeedbackStyles.ErrorClass},IsVisible=false }; body.Children.Add(error);
        CenteredEditorDialog dialog=null!;
        var confirm=EditorDialogChrome.ActionButton("确认删除",()=>
        { try { action(); dialog.Hide(); } catch(Exception ex) { error.Text=ex.Message; error.IsVisible=true; } });
        var cancel=EditorDialogChrome.ActionButton("取消",()=>dialog.Hide());
        dialog=new CenteredEditorDialog { Title="确认删除",Content=body,Footer=EditorDialogChrome.Actions(confirm,cancel) }; dialog.ShowAt(this);
    }
}