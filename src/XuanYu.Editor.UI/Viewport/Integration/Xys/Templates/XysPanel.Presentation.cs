using Avalonia.Controls;
using System.Globalization;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xyv;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    internal bool UsesAsset(Guid id) => _document.Package.Templates.Values.Any(t => t.Representation?.Asset == id);
    private Control AssetPreview(XysRepresentation? representation)
    {
        var content = new StackPanel { Spacing = 3 };
        if (representation is null) { content.Children.Add(Hint("未绑定表现资产 · 逻辑实体仍然合法")); return content; }
        try
        {
            string? path = _assetLibrary.Find(representation.Asset);
            if (path is null) { content.Children.Add(Hint("找不到 XYA 资产：" + representation.Asset)); return content; }
            var doc = XyvDocument.CreateBlank(XyvNativeScene.Compile); _assetLibrary.OpenAsset(path, doc);
            content.Children.Add(new XyvThumbnail(doc.Visual as XyvNativeScene) { Height = 155 });
            content.Children.Add(Hint(System.IO.Path.GetFileName(path) + " · " + representation.Size + (representation.SizeMode == "pixels" ? " px" : " m")));
            if (doc.Animations.Count > 0) content.Children.Add(Hint($"动画资源 · {doc.Animations.Count} 条通道 · 静态预览"));
        }
        catch (Exception error) { content.Children.Add(Hint("资产预览失败：" + error.Message)); }
        return content;
    }
    private void EditRepresentation() => Run(() =>
    {
        RequireValidSource(); var paths = _assetLibrary.Search("").ToArray();
        if (paths.Length == 0) { Status("XYA 当前没有 SVG 资源。"); return; }
        var current = _document.Package.Templates[_resource].Representation;
        string? path = current is null ? null : _assetLibrary.Find(current.Asset);
        var choice = new ComboBox { ItemsSource = paths.Select(p => System.IO.Path.GetRelativePath(_assetLibrary.DirectoryPath, p)).ToArray(),
            SelectedIndex = Math.Max(0, Array.IndexOf(paths, path)), MinWidth = 300 };
        var mode = new ComboBox { ItemsSource = new[] { "固定像素", "米制" }, SelectedIndex = current?.SizeMode == "meters" ? 1 : 0 };
        var size = new TextBox { Text = (current?.Size ?? 32).ToString(CultureInfo.InvariantCulture) };
        var body = new StackPanel { Spacing = 4 }; AddInput(body, "XYA 资产", choice); AddInput(body, "尺寸模式", mode); AddInput(body, "尺寸", size);
        ShowForm("绑定表现资产", body, () =>
        {
            var number = double.Parse(size.Text ?? "", CultureInfo.InvariantCulture);
            if (!double.IsFinite(number) || number <= 0) throw new InvalidDataException("尺寸必须为正有限值。");
            Guid id = _assetLibrary.GetOrCreateId(paths[choice.SelectedIndex]);
            _document.Edit(root => Template(root)["representation"] = new JsonObject
            { ["asset"] = id.ToString("D"), ["sizeMode"] = mode.SelectedIndex == 0 ? "pixels" : "meters", ["size"] = number });
            Refresh(true); AutoSave();
        });
    });
}