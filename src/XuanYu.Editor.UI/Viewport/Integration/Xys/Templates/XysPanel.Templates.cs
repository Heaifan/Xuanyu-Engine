using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private JsonObject Template(JsonObject root) => XysResourceEdits.Resource(root, "templates", _resource);
    private JsonObject Member(JsonObject root) => XysResourceEdits.Find(Template(root)["members"]!.AsArray(), _field);
    private static string DisplayJson(JsonNode? value) => value is JsonValue v && v.TryGetValue<string>(out var text)
        ? text : value?.ToJsonString() ?? "null";

    private void RefreshTemplateRows(JsonObject selected)
    {
        var definition = _document.Package.Templates[_resource];
        if (_mode == 4)
        {
            _rows.Children.Add(Hint("定义预览（尚未实例化）"));
            _rows.Children.Add(Hint($"根组件 {definition.Components.Count} · 成员槽位 {definition.Members.Count} · 展开实体 {definition.EntityCount}"));
            _rows.Children.Add(AssetPreview(definition.Representation)); return;
        }
        if (_mode == 2 && !definition.Components.Any(c => c.Component.Schema.Id == _field) ||
            _mode == 3 && !definition.Members.Any(m => m.Id == _field)) _field = "";
        _rows.Children.Add(AssemblyNode("", "▾ " + definition.Name, "根实体"));
        _rows.Children.Add(Hint($"展开实体 {definition.EntityCount} · 直接成员 {definition.Members.Count}"));
        if (_mode == 2) ShowComponentNodes(definition); else ShowMemberNodes(definition);
    }
    private void ShowComponentNodes(XysTemplate definition)
    {
        _rows.Children.Add(Actions(("+ 组件", "挂载组件", AddTemplateComponent), ("−", "移除组件", RemoveTemplateComponent),
            ("↑", "上移组件", () => MoveTemplateComponent(-1)), ("↓", "下移组件", () => MoveTemplateComponent(1))));
        foreach (var use in definition.Components)
        {
            string id = use.Component.Schema.Id;
            _rows.Children.Add(AssemblyNode(id, "◇ " + use.Component.Name, use.Component.Fields.Count + " 字段",
                Menu("移除组件", () => { _field = id; RemoveTemplateComponent(); })));
        }
        if (definition.Components.Count == 0) _rows.Children.Add(Hint("尚无组件，点击 + 组件挂载。"));
        _rows.Children.Add(Command("编辑组成成员 →", () => SelectMode(3)));
    }
    private void ShowMemberNodes(XysTemplate definition)
    {
        _rows.Children.Add(Actions(("+ 成员", "添加成员", () => EditMember(true)), ("✎", "编辑成员", () => EditMember(false)),
            ("▣", "复制成员", CopyTemplateMember), ("↑", "上移", () => MoveTemplateMember(-1)),
            ("↓", "下移", () => MoveTemplateMember(1)), ("−", "移除成员", RemoveTemplateMember)));
        foreach (var member in definition.Members)
        {
            string id = member.Id; var source = _document.Package.Templates[member.TemplateId];
            string name = "└ " + member.Name;
            var button = AssemblyNode(id, name, "× " + member.Count,
                Menu("编辑成员", () => { _field = id; EditMember(false); }),
                Menu("打开来源模板", () => SelectResource("templates", source.Id, source.Members.Count == 0 ? 2 : 3)),
                Menu("复制成员", () => { _field = id; CopyTemplateMember(); }),
                Menu("删除成员", () => { _field = id; RemoveTemplateMember(); }));
            ToolTip.SetTip(button, $"来源：{source.Name} · {source.Id} · 每份展开 {source.EntityCount}");
            _rows.Children.Add(button);
        }
        if (definition.Members.Count == 0) _rows.Children.Add(Hint("尚无成员，点击 + 成员装配。"));
        _rows.Children.Add(Command("编辑根组件 →", () => SelectMode(2)));
    }
    private Button AssemblyNode(string id, string name, string detail, params MenuItem[] menu)
    {
        var button = Command("", () => { _field = id; Refresh(false); NavigateSource(); }, id);
        var line = new Grid { ColumnDefinitions = new("*,Auto") };
        Place(line, Hint(name), 0); Place(line, Hint(detail), 0, 1);
        button.Content = line; button.Height = 30; button.Padding = new Thickness(2, 0);
        button.Margin = new Thickness(id.Length == 0 ? 0 : 5, 0, 0, 0);
        button.HorizontalAlignment = HorizontalAlignment.Stretch; button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        TopToolRow.Paint(button, _field == id);
        if (menu.Length > 0) button.ContextMenu = new ContextMenu { ItemsSource = menu };
        return button;
    }
}