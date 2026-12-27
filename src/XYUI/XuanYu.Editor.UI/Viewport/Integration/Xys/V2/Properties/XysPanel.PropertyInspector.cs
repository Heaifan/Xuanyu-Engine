using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using System.Text.Json.Nodes;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.UI.Right;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private XysComponent[] PropertyReferences() => _document.Package.Components.Values.Where(c => c.Fields.ContainsKey(_resource)).ToArray();
    private void InspectV2Property(JsonObject root, JsonObject property)
    {
        var refs = PropertyReferences();
        _inspector.Children.Add(new RightObjectHeader(ResourceName(property),
            "独立属性 · " + DisplayJson(property["type"]), PropertyGlyph("Types/tag", 16)));
        var settings = new StackPanel { Spacing = EditorSpacing.InspectorRowGap, Margin = new Thickness(EditorSpacing.InspectorPadding) };
        settings.Children.Add(PropertyFormRow("控件提示", ReadOnlyValue(property["editor"]?.GetValue<string>() ?? "auto"), 74, 12));
        settings.Children.Add(PropertyFormRow("最小值", ReadOnlyValue(property["min"]?.ToJsonString() ?? "未设置"), 74, 12));
        settings.Children.Add(PropertyFormRow("最大值", ReadOnlyValue(property["max"]?.ToJsonString() ?? "未设置"), 74, 12));
        var edit = LabeledCommand("编辑控件设置", "M2 11 L10 3 13 6 5 14 H2 Z M8 5 L11 8", EditSelectedProperty);
        edit.HorizontalAlignment = HorizontalAlignment.Stretch; edit.HorizontalContentAlignment = HorizontalAlignment.Left;
        settings.Children.Add(edit);
        var first = PropertyCard("编辑器设置", "property.settings", settings);
        _inspector.Children.Add(first);
        var body = new StackPanel { Margin = new Thickness(EditorSpacing.InspectorPadding) };
        foreach (var component in refs) body.Children.Add(PropertyReferenceRow(component));
        if (refs.Length > 0) body.Children.Add(new Border { Height = 1, Background = EditorTheme.Border, Margin = new Thickness(0,EditorSpacing.Sm,0,EditorSpacing.Lg) });
        body.Children.Add(PropertyText($"{refs.Length} 个组件使用此属性", 11, EditorTheme.TextSub));
        _inspector.Children.Add(PropertyCard("引用来源", "property.references", body));
        _inspector.Children.Add(PropertyNote("修改默认值只影响未覆盖的引用。"));
    }
    private Control PropertyReferenceRow(XysComponent component)
    {
        var labels = new StackPanel { Spacing = EditorSpacing.Micro, VerticalAlignment = VerticalAlignment.Center };
        labels.Children.Add(PropertyText(component.Name, 13, EditorTheme.TextMain));
        var row = new Grid { ColumnDefinitions = new("16,*,12"), ColumnSpacing = EditorSpacing.Md };
        Place(row, LeftSvgIcon.Create("Types/data"), 0); Place(row, labels, 0, 1);
        Place(row, LeftSvgIcon.Create("Controls/chevron-right",12), 0, 2);
        var button = Command("", () => SelectResource("components", component.Schema.Id, 1), "打开引用组件 · " + component.Name);
        button.Content = row; button.Height = 40; button.Padding = new Thickness(0,EditorSpacing.Micro);
        button.HorizontalAlignment = HorizontalAlignment.Stretch; button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        button.Background = Avalonia.Media.Brushes.Transparent; button.BorderBrush = Avalonia.Media.Brushes.Transparent;
        button.Resources["ButtonBorderBrushPointerOver"] = Avalonia.Media.Brushes.Transparent;
        return button;
    }
}