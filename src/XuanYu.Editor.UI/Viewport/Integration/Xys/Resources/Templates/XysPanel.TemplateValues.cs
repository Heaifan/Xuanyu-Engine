using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private TextBox MemberInput(string value, Action<string> apply)
    {
        var input = new TextBox { Text = value, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Stretch };
        ToolTip.SetTip(input, "Enter 提交并同步 JSON");
        input.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true; Run(() => apply(input.Text ?? ""));
        };
        return input;
    }
    private Control TemplateValueControl(JsonObject root, string component, JsonObject field, JsonNode? value, bool member)
    {
        string fieldId = XysResourceEdits.Id(field);
        string? type = field["type"] is JsonValue v ? v.GetValue<string>() : null;
        if (type == "Bool")
        {
            var check = new CheckBox { IsChecked = value!.GetValue<bool>(), Content = "启用" };
            check.Click += (_, _) => SetTemplateValue(component, fieldId, JsonValue.Create(check.IsChecked == true), false, member);
            return check;
        }
        if (type is not null && root["types"]!.AsArray().OfType<JsonObject>().FirstOrDefault(n => XysResourceEdits.Id(n) == type) is { } custom && custom["members"] is JsonArray members)
        {
            var items = members.OfType<JsonObject>().ToArray();
            var choice = new ComboBox { ItemsSource = items.Select(ResourceName).ToArray(),
                SelectedIndex = Array.FindIndex(items, n => XysResourceEdits.Id(n) == value!.GetValue<string>()), HorizontalAlignment = HorizontalAlignment.Stretch };
            choice.SelectionChanged += (_, _) =>
            {
                if (choice.SelectedIndex >= 0) SetTemplateValue(component, fieldId,
                    JsonValue.Create(XysResourceEdits.Id(items[choice.SelectedIndex])), false, member);
            };
            return choice;
        }
        bool plain = type == "String";
        void Apply(string text) => SetTemplateValue(component, fieldId, plain ? JsonValue.Create(text) : JsonNode.Parse(text), false, member);
        var input = MemberInput(plain ? value?.GetValue<string>() ?? "" : value?.ToJsonString() ?? "null", Apply);
        return EditorNumericSteps.Typed(input, type, field["unit"]?.GetValue<string>() ?? "",
            () => Run(() => Apply(input.Text ?? "")));
    }
    private void SetTemplateValue(string component, string field, JsonNode? value, bool reset, bool member) => Commit(root =>
    {
        if (member) XysTemplateEdits.SetMemberValue(Member(root), component, field, value, reset);
        else XysTemplateEdits.SetValue(Template(root), component, field, value, reset);
    });
}