using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private readonly HashSet<string> _collapsedResources = [];
    private void RefreshResources()
    {
        _resources.Children.Clear(); var root = Root; string search = _search.Text ?? "";
        foreach (var (key, label, mode) in new[] { ("types", "数据类型", 0), ("components", "数据组件", 1),
            ("relationTypes", "关系类型", 3), ("templates", "实体模板", 2) })
        {
            var matches = root[key]!.AsArray().OfType<JsonObject>().Where(node =>
                ResourceName(node).Contains(search, StringComparison.OrdinalIgnoreCase) ||
                XysResourceEdits.Id(node).Contains(search, StringComparison.OrdinalIgnoreCase)).ToArray();
            bool expanded = search.Length > 0 || !_collapsedResources.Contains(key);
            var header = Command($"{(expanded ? "▾" : "▸")}  {label}  ({matches.Length})", () =>
            {
                if (!_collapsedResources.Add(key)) _collapsedResources.Remove(key);
                RefreshResources();
            });
            header.Height = 24; header.HorizontalAlignment = HorizontalAlignment.Stretch;
            header.HorizontalContentAlignment = HorizontalAlignment.Left;
            header.Background = EditorTheme.PanelHeaderBg; _resources.Children.Add(header);
            if (!expanded) continue;
            foreach (var node in matches)
            {
                string id = XysResourceEdits.Id(node), name = ResourceName(node);
                int destination = key == "templates" ? (_mode == 4 ? 4 : node["members"] is JsonArray { Count: > 0 } ? 3 : mode) : mode;
                var row = Command(name, () => SelectResource(key, id, destination), id);
                row.Height = 24; row.HorizontalAlignment = HorizontalAlignment.Stretch;
                row.HorizontalContentAlignment = HorizontalAlignment.Left;
                row.Margin = new Thickness(5, 0, 0, 0); TopToolRow.Paint(row, _section == key && _resource == id);
                row.ContextMenu = ResourceMenu(key, id);
                _resources.Children.Add(row);
            }
        }
    }
    private ContextMenu ResourceMenu(string section, string id) => new() { ItemsSource = new[]
    { Menu("重命名", () => ResourceName(section, id)), Menu("复制", () => CopyResource(section, id)),
        Menu("删除", () => DeleteResource(section, id)) } };
    private static MenuItem Menu(string title, Action action)
    { var menu = new MenuItem { Header = title }; menu.Click += (_, _) => action(); return menu; }
    private void NewResource() => Run(() =>
    {
        RequireValidSource();
        if (_mode == 4) { Status("请切换至模板或组合模式创建资源。"); return; }
        string section = _section;
        var name = new TextBox { Text = section switch { "types" => "新类型", "components" => "新组件", "templates" => _mode == 3 ? "新组合" : "新模板", _ => "新关系" }, MinWidth = 230 };
        var kind = new ComboBox { ItemsSource = new[] { "enum", "struct" }, SelectedIndex = 0 };
        var body = new StackPanel { Spacing = 5, Children = { Hint("名称"), name } };
        if (section == "types") { body.Children.Add(Hint("类型种类")); body.Children.Add(kind); }
        ShowForm("新建资源", body, () =>
        {
            var node = XysResourceEdits.Create(section, name.Text ?? "", (string)kind.SelectedItem!);
            if (section == "templates" && _mode == 3) node["members"] = new JsonArray();
            _document.Edit(root => root[section]!.AsArray().Add(node));
            _resource = XysResourceEdits.Id(node); _field = ""; Refresh(true); AutoSave();
        });
    });
    private void ResourceName(string section, string id) => Run(() =>
    {
        RequireValidSource(); var name = new TextBox { Text = ResourceName(XysResourceEdits.Resource(Root, section, id)), MinWidth = 230 };
        ShowForm("重命名资源", name, () => { _document.Edit(root => XysResourceEdits.Resource(root, section, id)["name"] = name.Text ?? ""); Refresh(true); AutoSave(); });
    });
    private void CopyResource(string section, string id) => Commit(root =>
    {
        var copy = XysResourceEdits.Copy(XysResourceEdits.Resource(root, section, id), section switch { "types" => "type.", "components" => "cmp.", "templates" => "tpl.", _ => "rel." });
        root[section]!.AsArray().Add(copy); _section = section; _resource = XysResourceEdits.Id(copy); _field = ""; _mode = section switch { "types" => 0, "components" => 1, "templates" => copy["members"] is JsonArray { Count: > 0 } ? 3 : 2, _ => 3 };
    });
    private void DeleteResource(string section, string id) => Run(() =>
    {
        RequireValidSource(); ShowForm("删除资源", Hint("删除后将校验所有现有引用；若仍被依赖，请先移除引用。"), () =>
        { _document.Edit(root => XysResourceEdits.Remove(root[section]!.AsArray(), id)); Refresh(true); AutoSave(); });
    });
}