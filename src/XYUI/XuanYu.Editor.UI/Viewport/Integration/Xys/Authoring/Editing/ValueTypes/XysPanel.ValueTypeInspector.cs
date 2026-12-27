using Avalonia;
using Avalonia.Controls;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void InspectValueType(JsonObject root, JsonObject type)
    {
        bool isEnum = Entries(type) == "members";
        string kind = isEnum ? "枚举" : "结构体";
        if (_field.Length > 0)
        {
            var entry = XysResourceEdits.Find(type[Entries(type)]!.AsArray(), _field);
            _inspector.Children.Add(ComponentInspectorHead(ResourceName(entry),
                isEnum ? "枚举成员" : "结构体字段", "Nodes/file"));
            var body = new StackPanel { Spacing = EditorSpacing.InspectorRowGap, Margin = new Thickness(EditorSpacing.InspectorPadding) };
            body.Children.Add(PropertyFormRow(isEnum ? "成员名称" : "字段名称", JsonInput(entry["name"], "name", true), 74, 12));
            body.Children.Add(PropertyFormRow(isEnum ? "成员 ID" : "字段 ID", ReadOnlyValue(_field), 74, 12));
            if (isEnum) body.Children.Add(PropertyFormRow("枚举值", JsonInput(entry["value"], "value", false), 74, 12));
            else
            {
                body.Children.Add(PropertyFormRow("数据类型", ReadOnlyValue(DisplayJson(entry["type"])), 74, 12));
                body.Children.Add(PropertyFormRow("默认值", DefaultControl(root, entry), 74, 12));
            }
            var edit = LabeledCommand(isEnum ? "编辑成员" : "完整字段编辑", "M2 11 L10 3 13 6 5 14 H2 Z M8 5 L11 8", EditEntry);
            edit.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
            edit.HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Left; body.Children.Add(edit);
            var card = PropertyCard(isEnum ? "成员定义" : "字段定义", "type.entry", body);
            card.Margin = new Thickness(0,EditorSpacing.InspectorGroupGap - 2 * EditorSpacing.Xs,0,EditorSpacing.Lg); _inspector.Children.Add(card);
        }
        else
        {
            _inspector.Children.Add(ComponentInspectorHead(ResourceName(type), kind, "Types/code"));
        }
        var owner = new StackPanel { Spacing = EditorSpacing.InspectorRowGap, Margin = new Thickness(EditorSpacing.InspectorPadding) };
        owner.Children.Add(PropertyFormRow("名称", ReadOnlyValue(ResourceName(type)), 74, 12));
        owner.Children.Add(PropertyFormRow("稳定 ID", ReadOnlyValue(_resource), 74, 12));
        owner.Children.Add(PropertyText("类型种类：" + kind, 12, EditorTheme.TextSub));
        var info = PropertyCard("所属值类型", "type.owner", owner);
        if (_field.Length == 0) info.Margin = new Thickness(0,EditorSpacing.InspectorGroupGap - 2 * EditorSpacing.Xs,0,0);
        _inspector.Children.Add(info);
        if (_field.Length == 0) _inspector.Children.Add(PropertyNote("选择成员或字段后，可在此编辑其定义。"));
        _inspector.Children.Add(PropertyNote("变更定义时重新校验引用和默认值。"));
    }
}