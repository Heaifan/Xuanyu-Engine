using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void ShowV2Property(JsonObject property)
    {
        int count = PropertyReferences().Length;
        _rows.Children.Add(PropertyObjectHead(property, count));
        var body = new StackPanel { Spacing = EditorSpacing.Lg, Margin = new Thickness(EditorSpacing.Lg, EditorSpacing.Xl, EditorSpacing.Lg, EditorSpacing.Xxxl) };
        var card = PropertyCard("属性定义", "property.definition", body);
        card.Margin = new Thickness(0, EditorSpacing.Xl, 0, EditorSpacing.Xl); _rows.Children.Add(card);
        body.Children.Add(SourcePropertyRow("name", DefinitionRow("名称", MemberInput(ResourceName(property), text => Commit(r => Selected(r)!["name"] = text)))));
        body.Children.Add(SourcePropertyRow("id", DefinitionRow("稳定 ID", ReadOnlyValue(_resource))));
        body.Children.Add(SourcePropertyRow("type", DefinitionRow("数据类型", ReadOnlyValue(DisplayJson(property["type"])))));
        body.Children.Add(SourcePropertyRow("default", DefinitionRow("默认值", V2Input(Root, property, property["default"], v => Commit(r => Selected(r)!["default"] = v)))));
        body.Children.Add(SourcePropertyRow("unit", DefinitionRow("计量单位", MemberInput(property["unit"]?.GetValue<string>() ?? "", text => Commit(r => Selected(r)!["unit"] = text)))));
        body.Children.Add(SourcePropertyRow("description", DefinitionRow("描述", MemberInput(property["description"]?.GetValue<string>() ?? "", text => Commit(r => Selected(r)!["description"] = text)))));
        var tools = new WrapPanel();
        var edit = LabeledCommand("完整属性编辑", "M2 11 L10 3 13 6 5 14 H2 Z M8 5 L11 8", EditSelectedProperty);
        edit.Margin = new Thickness(0, 0, EditorSpacing.Md, EditorSpacing.Xs); tools.Children.Add(edit);
        var types = LabeledCommand("自定义值类型", "M2 14 L8 2 14 14 M4 10 H12", () => NewResource("types"));
        types.Margin = new Thickness(0, 0, 0, EditorSpacing.Xs); tools.Children.Add(types);
        _rows.Children.Add(tools);
        _rows.Children.Add(PropertyNote("属性定义由所有引用共享；组件覆盖值保持独立。"));
    }
    private void EditSelectedProperty() => Run(() => { RequireValidSource(); ShowEntryForm(Selected(Root)!, "property", false); });
    private Control V2Input(JsonObject root, JsonObject field, JsonNode? value, Action<JsonNode?> apply)
    {
        string? type = field["type"] is JsonValue v ? v.GetValue<string>() : null;
        if (type == "Bool")
        {
            var check = new CheckBox { IsChecked = value!.GetValue<bool>(), Content = "启用" };
            check.Click += (_, _) => apply(JsonValue.Create(check.IsChecked == true)); return check;
        }
        if (type is not null && root["types"]!.AsArray().OfType<JsonObject>().FirstOrDefault(n => XysResourceEdits.Id(n) == type) is { } custom && custom["members"] is JsonArray members)
        {
            var items = members.OfType<JsonObject>().ToArray();
            var choice = EditorPropertyChoices.Choice(items.Select(ResourceName),
                Array.FindIndex(items, n => XysResourceEdits.Id(n) == value!.GetValue<string>()));
            choice.SelectionChanged += (_, _) => { if (choice.SelectedIndex >= 0) apply(JsonValue.Create(XysResourceEdits.Id(items[choice.SelectedIndex]))); }; return choice;
        }
        bool plain = type == "String";
        return MemberInput(plain ? value?.GetValue<string>() ?? "" : value?.ToJsonString() ?? "null", text => apply(plain ? JsonValue.Create(text) : JsonNode.Parse(text)));
    }
}