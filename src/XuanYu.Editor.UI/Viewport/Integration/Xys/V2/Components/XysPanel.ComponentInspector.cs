using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using System.Text.Json.Nodes;
using XuanYu.Editor.UI.Left;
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
            _inspector.Children.Add(ComponentInspectorHead(ResourceName(definition), "属性引用 · " + id, "Nodes/file"));
            AddComponentReferenceInspector(root, definition, use, id);
        }
        else
        {
            _inspector.Children.Add(ComponentInspectorHead(ResourceName(component), "属性组件 · " + _resource, "Types/data"));
            var body = new StackPanel { Spacing = 8, Margin = new Thickness(11) };
            body.Children.Add(PropertyFormRow("名称", ReadOnlyValue(ResourceName(component)), 74, 12));
            body.Children.Add(PropertyFormRow("稳定 ID", ReadOnlyValue(_resource), 74, 12));
            body.Children.Add(Hint("选择左侧表格中的属性，编辑组件覆盖值。"));
            var card = PropertyCard("组件信息", "component.info", body);
            card.Margin = new Thickness(0, 12, 0, 14); _inspector.Children.Add(card);
        }
        var refs = new StackPanel { Margin = new Thickness(11, 8, 11, 12) };
        foreach (var template in _document.Package.Templates.Values.Where(t => t.Components.Any(c => c.Component.Schema.Id == _resource)))
            refs.Children.Add(ComponentEntityReference(template));
        if (refs.Children.Count == 0) refs.Children.Add(PropertyText("暂无直接引用此组件的实体模板", 12, EditorTheme.TextSub));
        _inspector.Children.Add(PropertyCard("引用此组件的实体", "component.entities", refs));
    }
    private void AddComponentReferenceInspector(JsonObject root, JsonObject definition, JsonObject use, string id)
    {
        var fields = new StackPanel { Spacing = 8, Margin = new Thickness(11, 11, 11, 13) };
        fields.Children.Add(PropertyFormRow("来源属性", ReadOnlyValue(ResourceName(definition)), 74, 12));
        fields.Children.Add(PropertyFormRow("数据类型", ReadOnlyValue(DisplayJson(definition["type"])), 74, 12));
        fields.Children.Add(PropertyFormRow("继承值", ReadOnlyValue(DisplayJson(definition["default"])), 74, 12));
        bool overridden = use.ContainsKey("default");
        fields.Children.Add(PropertyFormRow(overridden ? "覆盖值" : "当前值", V2Input(root, definition,
            overridden ? use["default"] : definition["default"], v => Commit(r => XysV2Edits.SetPropertyDefault(Selected(r)!, id, v, false))), 74, 12));
        var card = PropertyCard("当前来源属性", "component.source", fields);
        card.Margin = new Thickness(0, 12, 0, 12); _inspector.Children.Add(card);
        var tools = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) };
        var reset = LabeledCommand("恢复继承值", "M6 2 L1 7 6 12 M1 7 H10 Q15 7 15 13", () =>
        {
            if (!overridden) { Status("当前属性已继承来源默认值。"); return; }
            Commit(r => XysV2Edits.SetPropertyDefault(Selected(r)!, id, null, true));
        });
        reset.Margin = new Thickness(0, 0, 6, 4); tools.Children.Add(reset);
        var source = LabeledCommand("打开来源", "M6 3 H13 V10 M13 3 L6 10 M9 13 H3 V7", OpenComponentProperty);
        source.Margin = new Thickness(0, 0, 0, 4); tools.Children.Add(source);
        _inspector.Children.Add(tools);
    }
    private static Control ComponentInspectorHead(string title, string detail, string key)
    {
        var labels = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
        labels.Children.Add(PropertyText(title, 16, EditorTheme.TextMain, true));
        labels.Children.Add(PropertyText(detail, 11, EditorTheme.TextSub));
        var icon = new Border { Width = 28, Height = 28, Background = EditorTheme.AccentSoft,
            CornerRadius = EditorControlStyles.Radius, Child = PropertyGlyph(key, 16) };
        var row = new Grid { ColumnDefinitions = new("28,*"), ColumnSpacing = 8 };
        Place(row, icon, 0); Place(row, labels, 0, 1);
        var frame = EditorContainerLayout.Frame(row); frame.Height = 52; frame.Padding = new Thickness(12, 6); return frame;
    }
    private Control ComponentEntityReference(XysTemplate template)
    {
        var labels = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        labels.Children.Add(PropertyText(template.Name, 13, EditorTheme.TextMain, true));
        labels.Children.Add(PropertyText(template.Id, 11, EditorTheme.TextSub));
        var row = new Grid { ColumnDefinitions = new("16,*,12"), ColumnSpacing = 8 };
        Place(row, PropertyGlyph("Types/model", 16), 0); Place(row, labels, 0, 1);
        Place(row, LeftSvgIcon.Create("Controls/chevron-right", 12), 0, 2);
        var button = Command("", () => SelectResource("templates", template.Id, 2), "打开实体模板 · " + template.Name);
        button.Content = row; button.Height = 42; button.Padding = new Thickness(8, 2);
        button.HorizontalAlignment = HorizontalAlignment.Stretch; button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        button.Background = EditorTheme.AccentSoft; button.BorderBrush = Brushes.Transparent;
        button.Resources["ButtonBackgroundPointerOver"] = EditorTheme.Hover;
        button.Resources["ButtonBorderBrushPointerOver"] = Brushes.Transparent;
        button.Margin = new Thickness(0, 0, 0, 4); return button;
    }
}