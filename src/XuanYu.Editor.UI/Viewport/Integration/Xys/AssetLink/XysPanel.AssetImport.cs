using Avalonia.Controls;
using Avalonia.Platform.Storage;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private async Task ImportRepresentationAsync()
    {
        try
        {
            RequireValidSource(); string target = _resource;
            var files = await TopLevel.GetTopLevel(this)!.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            { Title = "导入 SVG", AllowMultiple = false,
                FileTypeFilter = [new FilePickerFileType("SVG") { Patterns = ["*.svg"] }] });
            if (files.Count == 0) return;
            var doc = XyvDocument.CreateBlank(XyvNativeScene.Compile);
            using (var input = await files[0].OpenReadAsync()) doc.Open(input);
            var name = new TextBox { Text = System.IO.Path.GetFileNameWithoutExtension(files[0].Name), MinWidth = 230 };
            var folders = _assetLibrary.TypedFolders(SymbolDocumentKind.Primitive).ToArray();
            var choice = new ComboBox { ItemsSource = folders.Select(VectorAssetLibrary.FolderLabel).ToArray(), SelectedIndex = 0 };
            var body = new StackPanel { Spacing = 4 }; AddInput(body, "资产名称", name); AddInput(body, "保存目录", choice);
            ShowForm("导入并绑定 XYA 资产", body, () =>
            {
                string path = _assetLibrary.SaveTyped(folders[choice.SelectedIndex], name.Text ?? "", doc);
                BindRepresentation(target, _assetLibrary.GetOrCreateId(path));
            });
        }
        catch (Exception error) { Status(error.Message); }
    }
}