using Avalonia.Controls;
using Avalonia.Layout;
using System.Globalization;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;
using XuanYu.Editor.Xyv;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    internal Action<string?, string, Action<Guid>>? EditAssetInVector { get; set; }
    internal bool UsesAsset(Guid id) => _document.Package.Templates.Values.Any(t => t.Representation?.Asset == id);
    private Control AssetPreview(XysRepresentation? representation)
    {
        var content = new StackPanel { Spacing = 3 };
        var image = new Button { Content = "+" }; TopToolRow.StyleButton(image);
        ToolTip.SetTip(image, "图形资产操作");
        image.Width = 76; image.Height = 76; image.HorizontalAlignment = HorizontalAlignment.Left;
        string? path = null;
        try { if (representation is not null) path = _assetLibrary.Find(representation.Asset); }
        catch (Exception error) { ToolTip.SetTip(image, error.Message); }
        if (path is not null)
        {
            try
            {
                var doc = XyvDocument.CreateBlank(XyvNativeScene.Compile); _assetLibrary.OpenAsset(path, doc);
                image.Content = new XyvThumbnail(doc.Visual as XyvNativeScene) { Width = 64, Height = 64 };
            }
            catch (Exception error) { ToolTip.SetTip(image, error.Message); }
        }
        var items = new List<MenuItem> { Menu("从 XYA 选择资产", EditRepresentation),
            Menu("导入 SVG 文件", () => _ = ImportRepresentationAsync()),
            Menu("在 XYV 中新建", () => BeginRepresentationEdit(null)) };
        if (path is not null) items.Add(Menu("在 XYV 中编辑", () => BeginRepresentationEdit(path)));
        if (representation is not null)
        {
            items.Add(Menu("尺寸设置", EditRepresentationSize));
            items.Add(Menu("解除绑定", () => Commit(r => Template(r).Remove("representation"))));
        }
        var menu = new ContextMenu { ItemsSource = items };
        image.ContextMenu = menu; image.Click += (_, _) => menu.Open(image);
        content.Children.Add(image);
        content.Children.Add(Hint(path is not null ? System.IO.Path.GetFileNameWithoutExtension(path) :
            representation is null ? "添加图形" : "资产缺失 · 点击替换"));
        if (representation is not null)
            content.Children.Add(Hint(representation.Size + (representation.SizeMode == "pixels" ? " px" : " m")));
        return content;
    }
    private void BeginRepresentationEdit(string? path) => Run(() =>
    {
        RequireValidSource(); string target = _resource;
        var edit = EditAssetInVector ?? throw new InvalidOperationException("XYV 未连接。");
        edit(path, _document.Package.Templates[target].Name, id => BindRepresentation(target, id));
    });
    private void BindRepresentation(string target, Guid id)
    {
        RequireValidSource();
        _document.Edit(root =>
        {
            var template = XysResourceEdits.Resource(root, "templates", target);
            if (template["representation"] is not JsonObject representation)
            { representation = new JsonObject { ["sizeMode"] = "pixels", ["size"] = 32 }; template["representation"] = representation; }
            representation["asset"] = id.ToString("D");
        });
        Refresh(true); AutoSave();
    }
    private void EditRepresentation() => Run(() =>
    {
        RequireValidSource(); var paths = _assetLibrary.Search("").ToArray();
        if (paths.Length == 0) { Status("XYA 当前没有 SVG 资源。"); return; }
        string target = _resource;
        var current = _document.Package.Templates[target].Representation;
        string? path = current is null ? null : _assetLibrary.Find(current.Asset);
        var choice = new ComboBox { ItemsSource = paths.Select(p => System.IO.Path.GetRelativePath(_assetLibrary.DirectoryPath, p)).ToArray(),
            SelectedIndex = Math.Max(0, Array.IndexOf(paths, path)), MinWidth = 300 };
        ShowForm("选择表现资产", choice, () => BindRepresentation(target, _assetLibrary.GetOrCreateId(paths[choice.SelectedIndex])));
    });
    private void EditRepresentationSize() => Run(() =>
    {
        RequireValidSource(); var current = _document.Package.Templates[_resource].Representation!;
        var mode = new ComboBox { ItemsSource = new[] { "固定像素", "米制" }, SelectedIndex = current.SizeMode == "meters" ? 1 : 0 };
        var size = new TextBox { Text = current.Size.ToString(CultureInfo.InvariantCulture) };
        var body = new StackPanel { Spacing = 4 }; AddInput(body, "尺寸模式", mode); AddInput(body, "尺寸", size);
        ShowForm("表现尺寸", body, () =>
        {
            double number = double.Parse(size.Text ?? "", CultureInfo.InvariantCulture);
            _document.Edit(root => { var rep = Template(root)["representation"]!;
                rep["size"] = number; rep["sizeMode"] = mode.SelectedIndex == 0 ? "pixels" : "meters"; });
            Refresh(true); AutoSave();
        });
    });
}