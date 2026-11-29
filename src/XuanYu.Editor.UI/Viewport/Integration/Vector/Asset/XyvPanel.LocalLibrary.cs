using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform.Storage;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private string? _libraryDirectory;
    private readonly StackPanel _localAssets=new() { Spacing=2 };
    private readonly TextBox _assetName=new() { PlaceholderText="资产名称" };
    private Control BuildLocalLibrary()
    {
        var group=Group("本地矢量资产"); var body=new StackPanel { Spacing=3, Margin=new Avalonia.Thickness(6,3) };
        var choose=new Button { Content="选择资源目录" };
        StyleButton(choose); choose.HorizontalAlignment=HorizontalAlignment.Stretch;
        choose.Click+=async (_,_)=>await ChooseLibrary(); body.Children.Add(choose);
        body.Children.Add(_assetName);
        var actions=new WrapPanel(); Add(actions,"保存",SaveLibraryAsset); Add(actions,"刷新",RefreshLibrary);
        body.Children.Add(actions); body.Children.Add(_localAssets); group.AddControl(body);
        group.SetExpanded(false); return group;
    }
    private async Task ChooseLibrary()
    {
        try
        {
            var folders=await TopLevel.GetTopLevel(this)!.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title="选择矢量资产目录",AllowMultiple=false });
            if(folders.Count==0) return;
            _libraryDirectory=folders[0].TryGetLocalPath()??throw new InvalidOperationException("仅支持本地目录。"); RefreshLibrary();
        }
        catch(Exception ex) { _status.Text=ex.Message; }
    }
    private void RefreshLibrary()
    {
        _localAssets.Children.Clear(); if(_libraryDirectory is null) return;
        foreach(string path in Directory.EnumerateFiles(_libraryDirectory,"*.svg").Order())
            Add(_localAssets,Path.GetFileNameWithoutExtension(path),()=>OpenLibraryAsset(path));
    }
    private void OpenLibraryAsset(string path)
    {
        PrepareEdit(); var document=NewDocument(); using var stream=File.OpenRead(path);
        document.Open(stream); OpenPage(document,Path.GetFileNameWithoutExtension(path));
    }
    private void SaveLibraryAsset()
    {
        if(_libraryDirectory is null) throw new InvalidOperationException("先选择资源目录。");
        var name=(_assetName.Text??"").Trim();
        if(name.Length==0 || name.IndexOfAny(Path.GetInvalidFileNameChars())>=0 || name is "." or "..") throw new InvalidOperationException("请输入合法资产名称。");
        PrepareEdit(); if(_document.Layers.Count==0) throw new InvalidOperationException("空画布不能保存为资产。");
        string path=Path.Combine(_libraryDirectory,name+".svg");
        using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write)) _document.SaveEditable(stream);
        RefreshLibrary(); _status.Text=$"XYV 已保存：{path}";
    }
}