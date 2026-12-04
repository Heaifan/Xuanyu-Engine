using Avalonia.Controls;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private void AttachAssetMenu(Button button,string path)
    {
        var menu = LeftMenuStyle.Create();
        void Item(string title,Action action)
        {
            var item = LeftMenuStyle.Item(title,""); item.Click+=(_,_)=>Run(action); menu.Items.Add(item);
        }
        Item("打开编辑",()=>{ ShowVectorWorkspace(); OpenLibraryAsset(path); });
        Item("在资源树定位",()=>LocateGraphicResource(path));
        Item("添加到当前组合",()=>InsertAssetReference(path));
        Item("复制资产",()=>AssetNamePrompt(button,path,true));
        Item("重命名 / 移动至文件夹",()=>AssetNamePrompt(button,path,false));
        Item("查看引用关系",()=>ShowAssetReferences(button,path));
        Item("导出 SVG",()=>_ = ExportLibraryAsset(path));
        Item("删除资产",()=>ConfirmAssetDelete(button,path));
        button.ContextMenu=menu;
    }
    private void AssetNamePrompt(Button anchor,string path,bool copy)
    {
        var kind=VectorAssetLibrary.FolderKind(_sharedLibrary.FolderOf(path));
        var folders=_sharedLibrary.Folders().Where(f=>VectorAssetLibrary.FolderKind(f)==kind).ToArray();
        string folder=Path.GetRelativePath(_sharedLibrary.DirectoryPath,Path.GetDirectoryName(path)!);
        var name=new TextBox { Text=Path.GetFileNameWithoutExtension(path)+(copy?" 副本":""),MinWidth=220 };
        var target=new ComboBox { ItemsSource=folders.Select(VectorAssetLibrary.FolderLabel).ToArray(),
            SelectedIndex=Math.Max(0,Array.IndexOf(folders.ToArray(),folder=="."?"":folder)),
            HorizontalAlignment=Avalonia.Layout.HorizontalAlignment.Stretch };
        var error=new TextBlock { Classes={EditorFeedbackStyles.ErrorClass},IsVisible=false };
        var body=new StackPanel { Spacing=4,Children={Hint(copy?"复制资产":"重命名 / 移动资产"),name,target,error} };
        CenteredEditorDialog flyout=null!;
        var cancel=EditorDialogChrome.ActionButton("取消",()=>flyout.Hide());
        var confirm=EditorDialogChrome.ActionButton("确认",()=>
        {
            try
            {
                if (copy)
                {
                    var doc=NewDocument(); ReadLibraryDocument(path,doc);
                    _sharedLibrary.Save(folders[target.SelectedIndex],name.Text??"",doc);
                }
                else _sharedLibrary.Move(path,folders[target.SelectedIndex],name.Text??"");
                flyout.Hide(); RefreshAssetViews();
            }
            catch(Exception ex) { error.Text=ex.Message; error.IsVisible=true; _status.Text=ex.Message; }
        });
        flyout=new CenteredEditorDialog { Title=copy?"复制资产":"重命名 / 移动资产", Content=body,
            Footer=EditorDialogChrome.Actions(confirm,cancel) };
        flyout.ShowAt(anchor);
    }
    private void ConfirmAssetDelete(Button anchor,string path)
    {
        var error=new TextBlock { Classes={EditorFeedbackStyles.ErrorClass},IsVisible=false };
        var body=new StackPanel { Spacing=4,Children={Hint("永久删除此资产？未打开的旧场景可能仍引用它。"),error} };
        CenteredEditorDialog flyout=null!;
        var cancel=EditorDialogChrome.ActionButton("取消",()=>flyout.Hide());
        var confirm=EditorDialogChrome.ActionButton("确认删除",()=>
        {
            try
            {
                if(IsAssetReferenced(_sharedLibrary.GetOrCreateId(path))) throw new InvalidOperationException("资产仍被引用，请先解除绑定。");
                _sharedLibrary.Delete(path); flyout.Hide(); RefreshAssetViews();
            }
            catch(Exception ex) { error.Text=ex.Message; error.IsVisible=true; _status.Text=ex.Message; }
        });
        flyout=new CenteredEditorDialog { Title="确认删除资产", Content=body, Footer=EditorDialogChrome.Actions(confirm,cancel) };
        flyout.ShowAt(anchor);
    }
    private static StackPanel AssetDialogButtons() => new()
    { Orientation=Avalonia.Layout.Orientation.Horizontal, Spacing=6, HorizontalAlignment=Avalonia.Layout.HorizontalAlignment.Right };

    private void ShowAssetReferences(Button anchor,string path)
    {
        var id=_sharedLibrary.GetOrCreateId(path);
        var files=_sharedLibrary.ReferencingAssets(id).Select(p=>Path.GetRelativePath(_sharedLibrary.DirectoryPath,p));
        var pages=_pages.Items.Where(p=>p.Document.ReferenceIds.Contains(id)).Select(p=>"编辑页："+p.Name);
        string text=string.Join("\n",files.Concat(pages));
        CenteredEditorDialog flyout=null!;
        var confirm=EditorDialogChrome.ActionButton("确定",()=>flyout.Hide());
        flyout=new CenteredEditorDialog { Title="资产引用关系", Content=new ScrollViewer { MaxHeight=300,Content=Hint($"直接引用：\n{(text.Length==0?"无复合符号引用":text)}\n世界引用：{(AssetInUse?.Invoke(id)==true?"有":"无")}") }, Footer=EditorDialogChrome.Actions(confirm) };
        flyout.ShowAt(anchor);
    }

    private async Task ExportLibraryAsset(string path)
    {
        try
        {
            var doc=NewDocument(); ReadLibraryDocument(path,doc); doc.RefreshReferences(_sharedLibrary,_sharedLibrary.GetOrCreateId(path));
            await ExportExternalAsync(doc,Path.GetFileNameWithoutExtension(path));
        }
        catch(Exception ex) { _status.Text=ex.Message; }
    }
    private void RefreshAssetViews() { if (_graphicsTree is { } tree) tree.RefreshToolTree(null); else RefreshLibrary(); _assetWorkspace?.Reload(); }
}