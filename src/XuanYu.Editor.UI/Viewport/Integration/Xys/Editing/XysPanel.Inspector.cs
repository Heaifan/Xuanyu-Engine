using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using System.Text.Json.Nodes;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.UI.Right;
using XuanYu.Editor.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private readonly HashSet<string> _collapsedInspector = [];
    private void RefreshInspector(JsonObject root)
    {
        UpdateAssemblyLayout();
        _inspector.Children.Clear(); var resource = Selected(root);
        if (resource is null) { _inspector.Children.Add(EditorInspectorStyles.Empty("未选中资源")); return; }
        string type = _section switch { "types" => "数据类型", "components" => "数据组件",
            "relationTypes" => "关系类型", _ => "实体模板" };
        _inspector.Children.Add(new RightObjectHeader(new RightInspectorSnapshot(ResourceName(resource),
            type, _resource, "Types/data", []), (key, size) => LeftSvgIcon.Create(key, size)));
        if (_section == "templates") { RefreshTemplateInspector(root, resource); return; }
        var resourceFields = InspectorSection("资源定义");
        resourceFields.Children.Add(Property("名称", Hint(ResourceName(resource))));
        resourceFields.Children.Add(Property("资源 ID", Hint(_resource)));
        resourceFields.Children.Add(Command("重命名资源", () => ResourceName(_section, _resource)));
        if (_section == "relationTypes" || _field.Length == 0) return;
        var entry = XysResourceEdits.Find(resource[Entries(resource)]!.AsArray(), _field);
        var fields = InspectorSection("字段属性");
        fields.Children.Add(Property("字段 / 成员", Hint(ResourceName(entry))));
        fields.Children.Add(Property("稳定 ID", Hint(_field)));
        if (entry.ContainsKey("type"))
        {
            fields.Children.Add(Property("数据类型", Hint(DisplayJson(entry["type"]))));
            fields.Children.Add(Property("默认值", DefaultControl(root, entry)));
            fields.Children.Add(Property("单位", Hint(entry["unit"]?.GetValue<string>() ?? "—")));
            fields.Children.Add(Property("控件提示", Hint(entry["editor"]?.GetValue<string>() ?? "auto")));
        }
        else fields.Children.Add(Property("枚举值", JsonInput(entry["value"], "value", false)));
        fields.Children.Add(Command("完整属性编辑", EditEntry));
    }
    private StackPanel InspectorSection(string title)
    {
        var group = new RightPropertyGroup(title);
        group.SetExpanded(!_collapsedInspector.Contains(title));
        group.ExpandedChanged += expanded =>
        {
            if (expanded) _collapsedInspector.Remove(title); else _collapsedInspector.Add(title);
        };
        _inspector.Children.Add(group); return group.Rows;
    }
    private Control DefaultControl(JsonObject root, JsonObject entry)
    {
        string? type = entry["type"] is JsonValue value ? value.GetValue<string>() : null;
        if (type == "Bool")
        {
            var check = new CheckBox { IsChecked = entry["default"]!.GetValue<bool>(), Content = "启用" };
            check.Click += (_, _) => ChangeValue("default", JsonValue.Create(check.IsChecked == true)); return check;
        }
        if (type is not null && root["types"]!.AsArray().OfType<JsonObject>().FirstOrDefault(n => XysResourceEdits.Id(n) == type) is { } custom && custom["members"] is JsonArray members)
        {
            var items = members.OfType<JsonObject>().Select(n => (Id: XysResourceEdits.Id(n), Name: ResourceName(n))).ToArray();
            var combo = new ComboBox { ItemsSource = items.Select(n => n.Name + " · " + n.Id).ToArray(),
                SelectedIndex = Array.FindIndex(items, n => n.Id == entry["default"]!.GetValue<string>()) };
            combo.SelectionChanged += (_, _) => { if (combo.SelectedIndex >= 0) ChangeValue("default", JsonValue.Create(items[combo.SelectedIndex].Id)); }; return combo;
        }
        return JsonInput(entry["default"], "default", type == "String");
    }
    private Control JsonInput(JsonNode? value, string key, bool plain)
    {
        var input = new TextBox { Text = plain ? value?.GetValue<string>() : value?.ToJsonString() ?? "null", FontSize = 12 };
        ToolTip.SetTip(input, "Enter 提交并同步 JSON");
        input.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return; e.Handled = true;
            Run(() => ChangeValue(key, plain ? JsonValue.Create(input.Text ?? "") : JsonNode.Parse(input.Text ?? "")));
        };
        return input;
    }
    private void ChangeValue(string key, JsonNode? value) => Commit(root => XysResourceEdits.Find(EntryList(root), _field)[key] = value);
    private static Control Property(string label, Control input)
    {
        var row = new Grid { ColumnDefinitions = new("74,*"), ColumnSpacing = 4, MinHeight = 24, Margin = new Thickness(8, 1) };
        var caption = Hint(label); caption.Margin = new Thickness(0); caption.FontSize = 11;
        caption.VerticalAlignment = VerticalAlignment.Center;
        caption.TextWrapping = Avalonia.Media.TextWrapping.NoWrap;
        caption.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis;
        ToolTip.SetTip(caption, label);
        input.VerticalAlignment = VerticalAlignment.Center;
        Place(row, caption, 0); Place(row, input, 0, 1); return row;
    }
}