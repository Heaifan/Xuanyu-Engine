using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void ShowV2Component(JsonObject root, JsonObject component)
    {
        var uses = component["properties"]!.AsArray().OfType<JsonObject>().ToArray();
        if (!uses.Any(n => XysTemplateEdits.Ref(n) == _field)) _field = "";
        _rows.Children.Add(ComponentObjectHead(component, uses.Length));
        var body = new StackPanel();
        body.Children.Add(ComponentTableTools());
        body.Children.Add(new Border { Child = ComponentColumns(["属性名称", "类型", "当前默认值"], false, true),
            Height = 28, Background = EditorTheme.PanelHeaderBg, BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(0, 1, 0, 1) });
        foreach (var use in uses)
        {
            string id = XysTemplateEdits.Ref(use);
            body.Children.Add(ComponentTableRow(XysResourceEdits.Resource(root, "properties", id), use, id));
        }
        var note = Hint(uses.Length == 0 ? "从属性库添加引用，开始定义组件。" : "* 表示已覆盖属性库默认值；可从右侧检查器恢复继承。");
        note.Margin = new Thickness(12, 8, 12, 10); note.FontSize = 11;
        body.Children.Add(note);
        var card = PropertyCard("组件定义", "component.definition", body);
        card.Margin = new Thickness(0, 16, 0, 16); _rows.Children.Add(card);
        var tools = new WrapPanel();
        var edit = LabeledCommand("完整组件编辑", "M3 2 H13 V14 H3 Z M5 5 H11 M5 8 H11 M5 11 H9", EditComponentDefinition);
        edit.Margin = new Thickness(0, 0, 8, 4); tools.Children.Add(edit);
        var source = LabeledCommand("打开属性来源", "M6 3 H13 V10 M13 3 L6 10 M9 13 H3 V7", OpenComponentProperty);
        source.Margin = new Thickness(0, 0, 0, 4); tools.Children.Add(source);
        _rows.Children.Add(tools);
        _rows.Children.Add(PropertyNote("组件只记录属性引用与覆盖值，不复制属性定义。"));
    }
    private void OpenComponentProperty()
    {
        if (_field.Length == 0) { Status("请先选择一项属性引用。"); return; }
        SelectResource("properties", _field, 0);
    }
    private void EditComponentDefinition() => Run(() =>
    {
        RequireValidSource(); var component = Selected(Root)!;
        string id = _resource;
        var name = new TextBox { Text = ResourceName(component), MinWidth = 260 };
        var body = new StackPanel { Spacing = 8 };
        body.Children.Add(DefinitionRow("名称", name));
        body.Children.Add(DefinitionRow("稳定 ID", ReadOnlyValue(id)));
        body.Children.Add(DefinitionRow("属性引用", ReadOnlyValue(component["properties"]!.AsArray().Count.ToString())));
        body.Children.Add(Hint("属性引用的增删、排序与默认值覆盖在组件工作区直接编辑。"));
        ShowForm("编辑组件定义", body, () =>
        { _document.Edit(r => XysResourceEdits.Resource(r, "components", id)["name"] = name.Text ?? ""); Refresh(true); AutoSave(); });
    });
    private void AddV2Property() => Run(() =>
    {
        RequireValidSource(); var used = Selected(Root)!["properties"]!.AsArray().Select(n => XysTemplateEdits.Ref(n!)).ToHashSet();
        var available = _document.Package.Properties.Values.Where(p => !used.Contains(p.Id)).ToArray();
        if (available.Length == 0) { Status("没有可添加的独立属性。"); return; }
        var choice = new ComboBox { ItemsSource = available.Select(p => p.Name + " · " + p.Id).ToArray(), SelectedIndex = 0, MinWidth = 240 };
        ShowForm("添加属性引用", choice, () =>
        {
            string id = available[choice.SelectedIndex].Id;
            _document.Edit(r => XysV2Edits.AddProperty(Selected(r)!, id)); _field = id; Refresh(true); AutoSave();
        });
    });
    private void MoveV2Property(int delta)
    { if (_field.Length > 0) Commit(r => XysV2Edits.MoveProperty(Selected(r)!, _field, delta)); }
    private void RemoveV2Property()
    {
        if (_field.Length == 0) return; string id = _field;
        ShowForm("移除属性引用", Hint("仅移除此组件的引用；已存在的实体覆盖会重新校验。"), () =>
        {
            _document.Edit(r => { var component = Selected(r)!; component["properties"]!.AsArray().Remove(XysV2Edits.PropertyUse(component, id)); });
            _field = ""; Refresh(true); AutoSave();
        });
    }
}