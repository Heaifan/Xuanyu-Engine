using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using System.Text.Json.Nodes;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.UI.Right;
using XuanYu.Editor.Xys;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void InspectV2Component(JsonObject root, JsonObject component)
    {
        if (_field.Length > 0)
        {
            string id = _field;
            var definition = XysResourceEdits.Resource(root, "properties", id);
            var use = XysV2Edits.PropertyUse(component, id);
            _inspector.Children.Add(ComponentInspectorHead(ResourceName(definition), "属性引用", "Nodes/file"));
            AddComponentReferenceInspector(root, definition, use, id);
        }
        else
        {
            _inspector.Children.Add(ComponentInspectorHead(ResourceName(component), "属性组件", "Types/blocks"));
            var body = new StackPanel { Spacing = EditorSpacing.InspectorRowGap, Margin = new Thickness(EditorSpacing.InspectorPadding) };
            body.Children.Add(PropertyFormRow("名称", ReadOnlyValue(ResourceName(component)), 74, 12));
            body.Children.Add(PropertyFormRow("稳定 ID", ReadOnlyValue(_resource), 74, 12));
            body.Children.Add(Hint("选择左侧表格中的属性，编辑组件覆盖值。"));
            var card = PropertyCard("组件信息", "component.info", body);
            _inspector.Children.Add(card);
        }
        var refs = new StackPanel { Margin = new Thickness(EditorSpacing.InspectorPadding) };
        foreach (var template in _document.Package.Templates.Values.Where(t => t.Components.Any(c => c.Component.Schema.Id == _resource)))
            refs.Children.Add(ComponentEntityReference(template));
        if (refs.Children.Count == 0) refs.Children.Add(PropertyText("暂无直接引用此组件的实体模板", 12, EditorTheme.TextSub));
        _inspector.Children.Add(PropertyCard("引用此组件的实体", "component.entities", refs));
    }
    private void AddComponentReferenceInspector(JsonObject root, JsonObject definition, JsonObject use, string id)
    {
        var fields = new StackPanel { Spacing = EditorSpacing.InspectorRowGap, Margin = new Thickness(EditorSpacing.InspectorPadding) };
        fields.Children.Add(PropertyFormRow("来源属性", ReadOnlyValue(ResourceName(definition)), 74, 12));
        fields.Children.Add(PropertyFormRow("数据类型", ReadOnlyValue(DisplayJson(definition["type"])), 74, 12));
        fields.Children.Add(PropertyFormRow("继承值", ReadOnlyValue(DisplayJson(definition["default"])), 74, 12));
        bool overridden = use.ContainsKey("default");
        fields.Children.Add(PropertyFormRow(overridden ? "覆盖值" : "当前值", V2Input(root, definition,
            overridden ? use["default"] : definition["default"], v => Commit(r => XysV2Edits.SetPropertyDefault(Selected(r)!, id, v, false))), 74, 12));
        var card = PropertyCard("当前来源属性", "component.source", fields);
        _inspector.Children.Add(card);
        var tools = new WrapPanel { Margin = new Thickness(0, 0, 0, EditorSpacing.Xl) };
        var reset = LabeledCommand("恢复继承值", EditorIconPaths.Inherit, () =>
        {
            if (!overridden) { Status("当前属性已继承来源默认值。"); return; }
            Commit(r => XysV2Edits.SetPropertyDefault(Selected(r)!, id, null, true));
        });
        reset.Margin = new Thickness(0, 0, EditorSpacing.Sm, EditorSpacing.Xs); tools.Children.Add(reset);
        var source = LabeledCommand("打开来源", "M6 3 H13 V10 M13 3 L6 10 M9 13 H3 V7", OpenComponentProperty);
        source.Margin = new Thickness(0, 0, 0, 4); tools.Children.Add(source);
        _inspector.Children.Add(tools);
    }
    private static Control ComponentInspectorHead(string title, string detail, string key) =>
        new RightObjectHeader(title, detail, PropertyGlyph(key, 16));
    private Control ComponentEntityReference(XysTemplate template)
    {
        var labels = new StackPanel { Spacing = EditorSpacing.Micro, VerticalAlignment = VerticalAlignment.Center };
        labels.Children.Add(PropertyText(template.Name, 13, EditorTheme.TextMain, true));
        var row = new Grid { ColumnDefinitions = new("16,*,12"), ColumnSpacing = EditorSpacing.Md };
        Place(row, EntityGlyph(template, 16), 0); Place(row, labels, 0, 1);
        Place(row, LeftSvgIcon.Create("Controls/chevron-right", 12), 0, 2);
        var button = Command("", () => SelectResource("templates", template.Id, 2), "打开实体模板 · " + template.Name);
        button.Content = row; button.Height = 42; button.Padding = new Thickness(EditorSpacing.Md, EditorSpacing.Micro);
        button.HorizontalAlignment = HorizontalAlignment.Stretch; button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        button.Background = EditorTheme.AccentSoft; button.BorderBrush = Brushes.Transparent;
        button.Resources["ButtonBackgroundPointerOver"] = EditorTheme.Hover;
        button.Resources["ButtonBorderBrushPointerOver"] = Brushes.Transparent;
        button.Margin = new Thickness(0, 0, 0, EditorSpacing.Xs); return button;
    }
}