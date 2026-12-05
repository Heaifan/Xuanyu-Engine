using Avalonia.Controls;
using Avalonia.Platform.Storage;
using XuanYu.Editor.Xyv;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XyaPanel
{
    private void NewFolder()=>Prompt("新建文件夹","",false,(_,name)=>
    { _folder=_library.CreateFolder(RequireFolder(),name); _page=0; ReloadAfterChange(Path.Combine(_library.DirectoryPath,_folder)); });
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
}