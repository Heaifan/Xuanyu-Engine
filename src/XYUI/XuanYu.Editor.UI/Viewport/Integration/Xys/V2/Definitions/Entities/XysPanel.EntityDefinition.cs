using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using System.Text.Json.Nodes;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void ShowComponentNodes(XysTemplate definition)
    {
        var body = new StackPanel();
        var bar = new WrapPanel { Margin = new Thickness(EditorSpacing.Lg) };
        bar.Children.Add(LabeledCommand("添加组件", "M8 2 V14 M2 8 H14", AddTemplateComponent));
        foreach (var (tip, path, action) in new (string, string, Action)[]
        {
            ("上移组件", "M8 14 V2 M3 7 L8 2 13 7", () => MoveTemplateComponent(-1)),
            ("下移组件", "M8 2 V14 M3 9 L8 14 13 9", () => MoveTemplateComponent(1)),
            ("移除组件", "M3 7 H13 V9 H3 Z", RemoveTemplateComponent)
        })
        {
            var button = IconCommand(tip, path, action); button.Margin = new Thickness(EditorSpacing.Xs,0,0,0); bar.Children.Add(button);
        }
        body.Children.Add(bar);
        body.Children.Add(new Border { Child = EntityColumns(PropertyText("实体 / 组件 / 属性", 12, EditorTheme.TextSub),
            "当前值", "来源", true), Height = 28, Padding = new Thickness(EditorSpacing.Md,0), Background = EditorTheme.PanelHeaderBg,
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,1,0,1) });
        var root = Root; var template = Template(root);
        var children = definition.Components.Select(use => BuildEntityComponent(root, template, use)).ToArray();
        var tree = new EntityTreeNode("", definition.Name, "Types/model", () => SelectDefinitionNode(""), children,
            Asset: definition.Representation?.Asset, Origin: "模板");
        AddTree(body, [tree], _v2Field.Length > 0 ? _field + "/" + _v2Field : _field,
            $"main/{_resource}/definition", definitionColumns: true);
        var note = Hint("选中属性可在右侧编辑；结构体按字段展示，不修改来源组件。");
        note.Margin = new Thickness(EditorSpacing.Lg,EditorSpacing.Md,EditorSpacing.Lg,EditorSpacing.Lg); note.FontSize = 11; body.Children.Add(note);
        var card = PropertyCard("实体定义", "entity.definition", body);
        card.Margin = new Thickness(0,EditorSpacing.InspectorGroupGap - 2 * EditorSpacing.Xs,0,EditorSpacing.Xl); _rows.Children.Add(card);
        var tools = new WrapPanel();
        var edit = LabeledCommand("完整实体编辑", "M2 11 L10 3 13 6 5 14 H2 Z M8 5 L11 8", EditEntityDefinition);
        edit.Margin = new Thickness(0,0,EditorSpacing.Md,EditorSpacing.Xs); tools.Children.Add(edit);
        tools.Children.Add(LabeledCommand("打开组件来源", "M6 3 H13 V10 M13 3 L6 10 M9 13 H3 V7", OpenEntityComponent));
        _rows.Children.Add(tools); _rows.Children.Add(PropertyNote("当前值来自属性、组件或实体覆盖；不复制资源定义。"));
    }
    private EntityTreeNode BuildEntityComponent(JsonObject root, JsonObject template, XysComponentUse use)
    {
        string id = use.Component.Schema.Id;
        var fields = use.Component.Fields.Values.Select(field =>
        {
            var (definition, _, value, overridden) = V2FieldValues(root, template, null, id, field.Id);
            return new EntityTreeNode(id + "/" + field.Id, field.Name, "Nodes/file", () =>
            { _field = id; _v2Field = field.Id; RefreshInspector(Root); NavigateSource(); }, [],
                Value: EntityValueText(root, definition, value), Origin: overridden ? "覆盖" : "继承");
        }).ToArray();
        return new(id, use.Component.Name, "Types/data", () => SelectDefinitionNode(id), fields,
            () => new ContextMenu { ItemsSource = new[]
            {
                Menu("添加属性…", () => AddContextProperty(id, true)),
                Menu("新建属性…", () => CreateContextProperty(id, true)),
                Menu("打开组件来源", () => SelectResource("components", id, 1)),
                Menu("移除组件", () => { _field = id; RemoveTemplateComponent(); })
            } }, Origin: "组件");
    }
    private static Control EntityColumns(Control name, string value, string origin, bool header = false)
    {
        var grid = new Grid { ColumnDefinitions = new("1.25*,*,54"), ColumnSpacing = EditorSpacing.Sm };
        Place(grid, name, 0);
        foreach (var (text, column) in new[] { (value, 1), (origin, 2) })
        {
            var label = PropertyText(text, header ? 12 : 13, header || column == 2 ? EditorTheme.TextSub : EditorTheme.TextMain);
            ToolTip.SetTip(label, text); Place(grid, label, 0, column);
        }
        return grid;
    }
    private void EditEntityDefinition() => Run(() =>
    {
        RequireValidSource(); var definition = _document.Package.Templates[_resource];
        var name = new TextBox { Text = definition.Name, MinWidth = 250 };
        var body = new StackPanel { Spacing = EditorSpacing.InspectorRowGap };
        body.Children.Add(DefinitionRow("名称", name));
        body.Children.Add(DefinitionRow("资源 ID", ReadOnlyValue(definition.Id)));
        body.Children.Add(DefinitionRow("组件 / 成员", ReadOnlyValue($"{definition.Components.Count} / {definition.Members.Count}")));
        ShowForm("编辑实体定义", body, () =>
        { _document.Edit(r => XuanYu.Editor.Xys.XysResourceEdits.Resource(r, "templates", definition.Id)["name"] = name.Text ?? ""); Refresh(true); AutoSave(); });
    });
    private void OpenEntityComponent()
    {
        if (_field.Length == 0) { Status("请先选择组件或属性。"); return; }
        SelectResource("components", _field, 1);
    }
}