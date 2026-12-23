using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using XuanYu.Editor.Xya;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private bool CanCreateXys(ProjectFileNode? target) => CanManageFiles &&
        target is { IsDirectory: true } &&
        Path.GetRelativePath(RequireResources().Project.RootPath, target.Path) != "." &&
        RequireResources().ResolveFolderBinding(target.Path) == FolderSystem.Xys;

    private MenuItem XysCreationMenu(ProjectFileNode? target) => ResourceMenuGroup("XYS 独立资产",
        ProjectMenuItem("新建属性", () => RunAsync(() => CreateXysAsync(target, "property", "新建属性"))),
        ProjectMenuItem("新建组件", () => RunAsync(() => CreateXysAsync(target, "component", "新建组件"))),
        ProjectMenuItem("新建实体模板", () => RunAsync(() => CreateXysAsync(target, "template", "新建实体模板"))));

    private Task CreateXysAsync(ProjectFileNode? target, string kind, string title)
    {
        var node = target ?? SelectedNode;
        if (!CanCreateXys(node)) throw new InvalidOperationException("请选择绑定 XYS 的目录并停止模拟。");
        var resources = RequireResources(); string parent = node!.Path;
        var name = new TextBox { Text = title };
        ShowPrompt(title, "输入资产名称", name, "创建", () => ApplyFileOperation(resources, () =>
        {
            string value = (name.Text ?? "").Trim();
            string display = value.EndsWith(XysAssetDocument.Extension, StringComparison.OrdinalIgnoreCase)
                ? value[..^XysAssetDocument.Extension.Length].Trim() : value;
            if (display.Length == 0) throw new ArgumentException("请输入资产名称。");
            return resources.CreateXysAsset(parent, value, NewXysDocument(kind, display));
        }));
        return Task.CompletedTask;
    }

    private static XysAssetDocument NewXysDocument(string kind, string name)
    {
        string prefix = kind switch { "property" => "property.", "component" => "cmp.", "template" => "tpl.",
            _ => throw new ArgumentException("未知资产类别。", nameof(kind)) };
        var definition = new JsonObject { ["id"] = prefix + "a" + Guid.NewGuid().ToString("N"), ["name"] = name };
        switch (kind)
        {
            case "property": definition["type"] = "Int32"; definition["default"] = 0; break;
            case "component": definition["properties"] = new JsonArray(); break;
            case "template": definition["components"] = new JsonArray(); break;
        }
        return XysAssetDocument.Parse(JsonSerializer.Serialize(new { format = "XYS", version = XysAssetDocument.Version, kind, definition }));
    }
}