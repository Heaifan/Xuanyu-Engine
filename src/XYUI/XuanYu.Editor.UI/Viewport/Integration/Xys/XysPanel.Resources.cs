using Avalonia.Controls;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void RefreshResources()
    {
        _entityIconScenes.Clear(); _resources.Children.Clear(); var root = Root; string search = _search.Text ?? "";
        var groups = new List<EntityTreeNode>();
        foreach (var (key, label, mode) in new[] { ("properties", "属性库", 0), ("types", "值类型", 0), ("components", "组件库", 1),
            ("templates", "实体库", 2) })
        {
            if (root[key] is not JsonArray array) continue;
            var matches = array.OfType<JsonObject>().Where(node => ResourceName(node).Contains(search, StringComparison.OrdinalIgnoreCase)
                || XysResourceEdits.Id(node).Contains(search, StringComparison.OrdinalIgnoreCase)).ToArray();
            EntityTreeNode[] nodes;
            if (key == "templates")
            {
                bool IsComposite(JsonObject n) => _document.Package.Templates[XysResourceEdits.Id(n)].Members.Count > 0;
                nodes = [Folder("base", "基础模板", matches.Where(n => !IsComposite(n)).Select(n => ResourceNode(key, mode, n)).ToArray()),
                    Folder("composite", "复合模板", matches.Where(IsComposite).Select(n => ResourceNode(key, mode, n)).ToArray())];
            }
            else nodes = matches.Select(node => ResourceNode(key, mode, node)).ToArray();
            groups.Add(Folder(key, $"{label} ({matches.Length})", nodes));
        }
        _resourceCount.Text = $"{root.Where(p => p.Value is JsonArray).Sum(p => ((JsonArray)p.Value!).Count)} 项资源";
        RefreshPackageCaption();
        AddTree(_resources, groups, _section == "templates" && _mode == 3 && _field.Length > 0 ? _resource + "/" + _field : _resource, search.Length == 0 ? "resources" : "search");
    }
    private static EntityTreeNode Folder(string key, string label, IReadOnlyList<EntityTreeNode> children) =>
        new(key, label, "Nodes/folder", () => { }, children);
    private EntityTreeNode ResourceNode(string section, int mode, JsonObject node)
    {
        string id = XysResourceEdits.Id(node); int destination = section == "templates" && node["members"] is JsonArray { Count: > 0 } ? 3 : mode;
        IReadOnlyList<EntityTreeNode> children = section == "templates" ? BuildResourceMembers(id, id) : [];
        string icon = section switch { "properties" => "Nodes/file", "types" => "Types/code", "templates" => "Types/model", _ => "Types/data" };
        return new(id, ResourceName(node), icon, () => SelectResource(section, id, destination), children, () => ResourceMenu(section, id),
            section == "templates" ? _document.Package.Templates[id].Representation?.Asset : null);
    }
    private ContextMenu ResourceMenu(string section, string id) => new() { ItemsSource = new[]
    { Menu("重命名", () => ResourceName(section, id)), Menu("复制", () => CopyResource(section, id)), Menu("删除", () => DeleteResource(section, id)) } };
    private static MenuItem Menu(string title, Action action)
    { var menu = new MenuItem { Header = title }; menu.Click += (_, _) => action(); return menu; }
    private void NewResource() => NewResource(_section);
    private void NewResource(string section, bool composite = false, Action<JsonObject>? save = null, string? note = null) => Run(() =>
    {
        RequireValidSource(); if (_mode == 4 && _resource.Length > 0) { Status("请切换至定义或组合结构。"); return; }
        if (section == "properties")
        {
            if (save is null && _section != "properties") SelectMode(0);
            ShowEntryForm(XysV2Edits.NewProperty(), "property", true, save, note); return;
        }
        var name = new TextBox { Text = section switch { "types" => "新类型", "components" => "新组件", "templates" => composite ? "新复合模板" : "新基础模板", _ => throw new InvalidOperationException("未知资源类别。") }, MinWidth = 230 };
        var kind = new ComboBox { ItemsSource = new[] { "枚举（Enum）", "结构体（Struct）" }, SelectedIndex = 0 };
        var body = new StackPanel { Spacing = EditorSpacing.Sm, Children = { Hint("名称"), name } };
        if (section == "types") { body.Children.Add(Hint("类型种类")); body.Children.Add(kind); }
        if (composite) body.Children.Add(Hint("创建后进入组合结构，添加首个成员后自动归入复合模板目录。"));
        if (note is not null) body.Children.Add(Hint(note));
        ShowForm(section == "types" ? "新建自定义值类型" : section == "components" ? "新建组件" : composite ? "新建复合模板" : "新建资源", body, () =>
        {
            var node = section == "components" ? XysV2Edits.NewComponent(name.Text ?? "") :
                XysResourceEdits.Create(section, name.Text ?? "", kind.SelectedIndex == 0 ? "enum" : "struct");
            if (save is not null) { save(node); return; }
            _document.Edit(root => root[section]!.AsArray().Add(node));
            _section = section; _mode = section == "types" ? 0 : section == "components" ? 1 : composite ? 3 : 2;
            _resource = XysResourceEdits.Id(node); _field = _v2Field = ""; Refresh(true); AutoSave();
        });
    });
    private void ResourceName(string section, string id) => Run(() =>
    {
        RequireValidSource(); var name = new TextBox { Text = ResourceName(XysResourceEdits.Resource(Root, section, id)), MinWidth = 230 };
        ShowForm("重命名资源", name, () => { _document.Edit(root => XysResourceEdits.Resource(root, section, id)["name"] = name.Text ?? ""); Refresh(true); AutoSave(); });
    });
    private void CopyResource(string section, string id) => Commit(root =>
    {
        var copy = XysResourceEdits.Copy(XysResourceEdits.Resource(root, section, id), section switch { "properties" => "property.", "types" => "type.", "components" => "cmp.", "templates" => "tpl.", _ => throw new InvalidOperationException("未知资源类别。") });
        root[section]!.AsArray().Add(copy); _section = section; _resource = XysResourceEdits.Id(copy); _field = _v2Field = "";
        _mode = section switch { "properties" or "types" => 0, "components" => 1, "templates" => copy["members"] is JsonArray { Count: > 0 } ? 3 : 2, _ => throw new InvalidOperationException("未知资源类别。") };
    });
    private void DeleteResource(string section, string id) => Run(() =>
    {
        RequireValidSource(); ShowForm("删除资源", Hint("删除后将校验所有现有引用；若仍被依赖，请先移除引用。"), () =>
        { _document.Edit(root => XysResourceEdits.Remove(root[section]!.AsArray(), id)); Refresh(true); AutoSave(); }, dangerous: true);
    });
}