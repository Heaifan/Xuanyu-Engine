using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using XuanYu.Editor.Xyv;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XyaPanel
{
    private void NewFolder()=>Prompt("￐ￂﾽﾨￎￄﾼ￾ﾼ￐","",false,(_,name)=>{ _folder=_library.CreateFolder(_folder,name); _page=0; Reload(); });
    private void RenameFolder()
    {
        if(_folder.Length==0 || VectorAssetLibrary.IsTypedRoot(_folder)) throw new InvalidOperationException("ﾲﾻￄￜￒￆﾶﾯﾸ￹ￄ﾿ￂﾼﾡﾣ");
        Prompt("ￖ￘ￃ￼ￃ￻ / ￒￆﾶﾯￄ﾿ￂﾼ",Path.GetFileName(_folder),true,(parent,name)=>{ _folder=_library.MoveFolder(_folder,parent,name); _selected=null; _selection.Text="￉￐ￎﾴ￑ﾡￔ￱ￗￊﾲ￺"; _largePreview.Content=null; Reload(); },Path.GetDirectoryName(_folder)??"");
    }
    private void DeleteFolder()=>Confirm("ﾽ￶￉ﾾﾳ�﾿ￕￄ﾿ￂﾼﾣﾬ￈ﾷﾶﾨﾣ﾿",()=>{ _library.DeleteEmptyFolder(_folder); _folder=Path.GetDirectoryName(_folder)!; Reload(); });
    private void MoveAsset()
    {
        string path=RequireAsset(); Prompt("ￖ￘ￃ￼ￃ￻ / ￒￆﾶﾯￗￊﾲ￺",Path.GetFileNameWithoutExtension(path),true,(folder,name)=>
        { string target=_library.Move(path,folder,name); _folder=folder; _page=0; _search.Text=""; Reload(); SelectAsset(target); });
    }
    private void DeleteAsset()
    {
        string path=RequireAsset(); var id=_library.GetOrCreateId(path);
        if(_inUse(id)) throw new InvalidOperationException("ﾵﾱￇﾰￊ￀ﾽ￧ﾻ￲ﾱ￠ﾼﾭￒﾳ￈ￔￒ�ￓￃﾴￋￗￊﾲ￺ﾣﾬￇ￫ￏ￈ﾽ￢ﾳ�ﾰ￳ﾶﾨﾡﾣ");
        Confirm("ￓ￀ﾾￃ￉ﾾﾳ�ﾴￋ SVGﾣ﾿ￎﾴﾴ￲﾿ﾪﾵￄﾾ￉ﾳﾡﾾﾰ﾿￉ￄￜ￈ￔￒ�ￓￃￋ￼ﾡﾣ",()=>{ _library.Delete(path); _selected=null; _selection.Text="￉￐ￎﾴ￑ﾡￔ￱ￗￊﾲ￺"; _largePreview.Content=null; Reload(); });
    }
    private async Task ImportAsync()
    {
        try
        {
            var files=await TopLevel.GetTopLevel(this)!.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                { Title="ﾵﾼ￈￫ SVG ￎﾪￔﾪￋ￘", AllowMultiple=true, FileTypeFilter=[new("SVG") { Patterns=["*.svg"] }] });
            foreach(var file in files)
            {
                string path=file.TryGetLocalPath()??throw new InvalidOperationException("ﾽ￶ￖﾧﾳￖﾱﾾﾵ￘ SVGﾡﾣ");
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
        var buttons=new StackPanel { Orientation=Orientation.Horizontal,Spacing=6,HorizontalAlignment=HorizontalAlignment.Right };
        var flyout=new CenteredEditorDialog { Title=title, Content=body, Footer=buttons };
        var error=new TextBlock { TextWrapping=Avalonia.Media.TextWrapping.Wrap,MaxWidth=300 }; body.Children.Add(error);
        Add(buttons,"￈ﾷ￈ￏ",()=>{ try { apply(folders[combo.SelectedIndex],box.Text??""); flyout.Hide(); } catch(Exception ex) { error.Text=ex.Message; } });
        Add(buttons,"￈ﾡￏ￻",flyout.Hide); flyout.ShowAt(this);
    }
    private void Confirm(string text,Action action)
    {
        var body=new StackPanel { Spacing=4,Children={new TextBlock { Text=text,TextWrapping=Avalonia.Media.TextWrapping.Wrap,MaxWidth=300 }} };
        var buttons=new StackPanel { Orientation=Orientation.Horizontal,Spacing=6,HorizontalAlignment=HorizontalAlignment.Right };
        var flyout=new CenteredEditorDialog { Title="￈ﾷ￈ￏ￉ﾾﾳ�", Content=body, Footer=buttons };
        var error=new TextBlock { TextWrapping=Avalonia.Media.TextWrapping.Wrap,MaxWidth=300 }; body.Children.Add(error);
        Add(buttons,"￈ﾷ￈ￏ￉ﾾﾳ�",()=>{ try { action(); flyout.Hide(); } catch(Exception ex) { error.Text=ex.Message; } }); Add(buttons,"￈ﾡￏ￻",flyout.Hide); flyout.ShowAt(this);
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
        Item("￐ￂﾽﾨￎￄﾼ￾ﾼ￐","ﾣﾫ",NewFolder);
        if(folder is { Length: > 0 } && !VectorAssetLibrary.IsTypedRoot(folder))
        {
            Item("ￖ￘ￃ￼ￃ￻ / ￒￆﾶﾯￄ﾿ￂﾼ","?",RenameFolder);
            Item("￉ﾾﾳ�﾿ￕￄ﾿ￂﾼ","ﾡ￁",DeleteFolder);
        }
        menu.Items.Add(LeftMenuStyle.Divider());
        Item("￐ￂﾽﾨￔﾪￋ￘","ﾣﾫ",()=>_createSymbol(SymbolDocumentKind.Primitive,_folder));
        Item("￐ￂﾽﾨￗ￩ﾺￏ","ﾣﾫ",()=>_createSymbol(SymbolDocumentKind.Composite,_folder));
        Item("ﾵﾼ￈￫ SVG","",()=>_ = ImportAsync());
        Item("ￋﾢ￐ￂ","",Reload);
        return menu;
    }
}