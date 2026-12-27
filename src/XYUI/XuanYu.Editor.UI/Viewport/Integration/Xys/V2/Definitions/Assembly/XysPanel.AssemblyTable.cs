using Avalonia;
using Avalonia.Controls;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void ShowMemberNodes(XysTemplate definition)
    {
        var body = new StackPanel();
        var bar = new WrapPanel { Margin = new Thickness(EditorSpacing.Lg) };
        bar.Children.Add(LabeledCommand("添加成员", "M8 2 V14 M2 8 H14", () => EditMember(true, false), compact: true));
        var batch = LabeledCommand("批量添加", "M2 2 H10 V10 H2 Z M6 6 H14 V14 H6 Z", () => EditMember(true), compact: true);
        batch.Margin = new Thickness(EditorSpacing.Xs,0,0,0); bar.Children.Add(batch);
        foreach (var (tip, path, action) in new (string, string, Action)[]
        {
            ("复制成员", "M2 2 H10 V10 H2 Z M6 6 H14 V14 H6 Z", CopyTemplateMember),
            ("上移成员", "M8 14 V2 M3 7 L8 2 13 7", () => MoveTemplateMember(-1)),
            ("下移成员", "M8 2 V14 M3 9 L8 14 13 9", () => MoveTemplateMember(1)),
            ("移除成员", "M3 7 H13 V9 H3 Z", RemoveTemplateMember)
        })
        {
            var button = IconCommand(tip, path, action, compact: true); button.Margin = new Thickness(EditorSpacing.Xs,0,0,0); bar.Children.Add(button);
        }
        body.Children.Add(bar);
        body.Children.Add(new Border { Child = AssemblyColumns(PropertyText("成员",12,EditorTheme.TextSub),
            "覆盖值摘要", "来源模板", true), Height = 28, Padding = new Thickness(9,0), Background = EditorTheme.PanelHeaderBg,
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,1,0,1) });
        AddTree(body, [BuildDefinitionTree(definition)], _field, $"main/{_resource}/assembly", assemblyColumns: true);
        var note = Hint($"直接成员 {definition.Members.Count} · 展开实体 {definition.EntityCount}（含根节点）\n直接成员可独立编辑；嵌套节点可查看并跳转所属模板。");
        note.Margin = new Thickness(EditorSpacing.Lg,EditorSpacing.Md,EditorSpacing.Lg,EditorSpacing.Lg); note.FontSize = 11; body.Children.Add(note);
        var card = PropertyCard("组合结构", "entity.assembly", body);
        card.Margin = new Thickness(0,EditorSpacing.InspectorGroupGap - 2 * EditorSpacing.Xs,0,EditorSpacing.Xl); _rows.Children.Add(card);
        var tools = new WrapPanel();
        var edit = LabeledCommand("编辑成员", "M2 11 L10 3 13 6 5 14 H2 Z M8 5 L11 8", () =>
        { if (_field.Length == 0) Status("请先选择直接成员。"); else EditMember(false); });
        edit.Margin = new Thickness(0,0,EditorSpacing.Xs,EditorSpacing.Xs); tools.Children.Add(edit);
        tools.Children.Add(LabeledCommand("打开来源模板", "M6 3 H13 V10 M13 3 L6 10 M9 13 H3 V7", OpenSelectedMemberSource));
        _rows.Children.Add(tools); _rows.Children.Add(PropertyNote("成员名称与业务属性独立；批量添加生成独立成员 ID。"));
    }
    private static Control AssemblyColumns(Control name, string value, string origin, bool header = false)
    {
        var grid = new Grid { ColumnDefinitions = new("1.25*,0.9*,1.05*"), ColumnSpacing = 6 };
        Place(grid, name, 0);
        foreach (var (text, column) in new[] { (value, 1), (origin, 2) })
        {
            var label = PropertyText(text, header ? 12 : 13, header || column == 2 ? EditorTheme.TextSub : EditorTheme.TextMain);
            ToolTip.SetTip(label, text); Place(grid, label, 0, column);
        }
        return grid;
    }
    private static string MemberOverrideText(JsonObject root, string owner, string id)
    {
        var template = XysResourceEdits.Resource(root, "templates", owner);
        var member = XysResourceEdits.Find(template["members"]!.AsArray(), id);
        var values = member["overrides"]?["values"] as JsonObject;
        if (values is null) return "—";
        var texts = new List<string>();
        foreach (var component in values)
            foreach (var field in component.Value!.AsObject())
                texts.Add(EntityValueText(root, XysResourceEdits.Resource(root, "properties", field.Key), field.Value));
        return texts.Count == 0 ? "—" : string.Join(" / ", texts);
    }
    private void OpenSelectedMemberSource()
    {
        if (_field.Length == 0) { Status("请先选择直接成员。"); return; }
        OpenAssemblySource(_document.Package.Templates[_document.Package.Templates[_resource].Members.Single(m => m.Id == _field).TemplateId]);
    }
    private void OpenAssemblySource(XysTemplate source) => SelectResource("templates", source.Id, source.Members.Count == 0 ? 2 : 3);
}