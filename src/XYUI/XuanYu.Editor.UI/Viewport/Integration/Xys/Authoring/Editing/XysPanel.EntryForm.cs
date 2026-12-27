using Avalonia.Controls;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void ShowEntryForm(JsonObject original, string kind, bool adding,
        Action<JsonObject>? save = null, string? note = null)
    {
        string id = XysResourceEdits.Id(original); var node = (JsonObject)original.DeepClone();
        var name = new TextBox { Text = ResourceName(node), MinWidth = 280 };
        var body = new StackPanel { Spacing = EditorSpacing.Xs, Children = { Hint("名称"), name, Hint("稳定 ID：" + id) } };
        if (note is not null) body.Children.Add(Hint(note));
        var description = FieldText(node, "description", false);
        void Save() { if (save is null) SaveEntry(node, adding); else save(node); }
        if (kind == "members")
        {
            var value = FieldText(node, "value", true); AddInput(body, "枚举整数值", value); AddInput(body, "描述", description);
            ShowForm(adding ? "添加枚举成员" : "编辑枚举成员", body, () =>
            { node["name"] = name.Text ?? ""; node["value"] = JsonNode.Parse(value.Text ?? ""); SetOptional(node, "description", description); Save(); });
            return;
        }
        var type = FieldText(node, "type", true); var initial = FieldText(node, "default", true);
        var types = new[] { "Bool", "Int8", "UInt8", "Int16", "UInt16", "Int32", "UInt32", "Int64", "UInt64", "Float32", "Float64", "String", "Guid", "Vector2", "Vector3", "Vector4", "Quaternion", "EntityRef", "TemplateRef", "AssetRef" }
            .Concat(_document.Package.Types.Keys).ToArray();
        var choice = EditorPropertyChoices.TypeChoice(types, Array.IndexOf(types, node["type"] is JsonValue ? node["type"]!.GetValue<string>() : null));
        choice.SelectionChanged += (_, _) => { if (choice.SelectedItem is string value) type.Text = JsonValue.Create(value)!.ToJsonString(); };
        AddInput(body, "常用类型（选择后更新类型表达式）", choice); AddInput(body, "类型 JSON（支持 list/map/optional）", type);
        AddInput(body, "默认值 JSON", initial);
        var unit = FieldText(node, "unit", false); var min = FieldText(node, "min", true); var max = FieldText(node, "max", true);
        string[] editors = ["auto", "number", "slider", "checkbox", "select", "text", "multiline", "color", "asset", "entity"];
        var editor = EditorPropertyChoices.Choice(editors, Array.IndexOf(editors, node["editor"]?.GetValue<string>() ?? "auto"));
        AddInput(body, "单位", unit); AddInput(body, "控件提示", editor); AddInput(body, "最小值（可空）", min); AddInput(body, "最大值（可空）", max); AddInput(body, "描述", description);
        ShowForm(kind == "property" ? (adding ? "新建属性" : "编辑属性") : adding ? "添加字段" : "编辑字段", body, () =>
        {
            node["name"] = name.Text ?? ""; node["type"] = JsonNode.Parse(type.Text ?? ""); node["default"] = JsonNode.Parse(initial.Text ?? "");
            SetOptional(node, "unit", unit); SetOptional(node, "description", description);
            node["editor"] = (string)editor.SelectedItem!; SetOptionalJson(node, "min", min); SetOptionalJson(node, "max", max); Save();
        });
    }
    private void SaveEntry(JsonObject node, bool adding)
    {
        string id = XysResourceEdits.Id(node);
        _document.Edit(root => { var list = _section == "properties" ? root["properties"]!.AsArray() : EntryList(root);
            if (adding) list.Add(node.DeepClone()); else XysResourceEdits.Replace(list, id, node); });
        if (_section == "properties") { _resource = id; _field = ""; } else _field = id;
        Refresh(true); AutoSave();
    }
    private static TextBox FieldText(JsonObject node, string key, bool json) => new()
    { Text = node.ContainsKey(key) ? json ? node[key]?.ToJsonString() ?? "null" : node[key]?.GetValue<string>() ?? "" : "" };
    private static void AddInput(Panel body, string label, Control input) { body.Children.Add(Hint(label)); body.Children.Add(input); }
    private static void SetOptional(JsonObject node, string key, TextBox input)
    { if (string.IsNullOrEmpty(input.Text)) node.Remove(key); else node[key] = input.Text; }
    private static void SetOptionalJson(JsonObject node, string key, TextBox input)
    { if (string.IsNullOrWhiteSpace(input.Text)) node.Remove(key); else node[key] = JsonNode.Parse(input.Text); }
    private void ShowForm(string title, Control content, Action apply, Action? afterClose = null, bool dangerous = false)
    {
        var error = new TextBlock { Classes = { EditorFeedbackStyles.ErrorClass }, IsVisible = false };
        var body = new StackPanel { Spacing = EditorSpacing.Sm };
        if (content is TextBox) body.Children.Add(new TextBlock { Text = "请输入新的名称。", Foreground = EditorTheme.TextSub });
        body.Children.Add(content); body.Children.Add(error);
        CenteredEditorDialog dialog = null!;
        var confirm = EditorDialogChrome.ActionButton(dangerous ? "删除" : "确认", () =>
        {
            try { RequireValidSource(); apply(); dialog.Hide(); }
            catch (Exception e) { error.Text = e.Message; error.IsVisible = true; return; }
            if (afterClose is not null) Run(afterClose);
        });
        var cancel = EditorDialogChrome.ActionButton("取消", () => dialog.Hide());
        dialog = new CenteredEditorDialog { Title = title, Content = body, Footer = EditorDialogChrome.Actions(confirm, cancel) };
        if (dangerous) EditorDangerButtonStyle.Apply(confirm);
        dialog.ShowAt(this);
    }
}