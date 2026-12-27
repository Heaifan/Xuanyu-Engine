using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void InspectAssemblyMember(JsonObject root, JsonObject template, XysTemplate owner, XysMember member)
    {
        var source = _document.Package.Templates[member.TemplateId];
        var node = Member(root);
        _inspector.Children.Add(EntityInspectorHead(member.Name, "成员引用", source));
        var info = EntityInspectorCard("引用信息", "assembly.reference");
        info.Children.Add(PropertyFormRow("成员名称", MemberInput(member.Name, text => Commit(r => Member(r)["name"] = text)), 74, 12));
        info.Children.Add(PropertyFormRow("来源模板", ReadOnlyValue(source.Name), 74, 12));
        info.Children.Add(PropertyFormRow("稳定 ID", ReadOnlyValue(member.Id), 74, 12));
        info.Children.Add(PropertyFormRow("展开实体", ReadOnlyValue(source.EntityCount.ToString()), 74, 12));
        var actions = new WrapPanel();
        var edit = LabeledCommand("\u7F16\u8F91\u5F15\u7528", "M2 11 L10 3 13 6 5 14 H2 Z M8 5 L11 8", () => EditMember(false), compact: true);
        ToolTip.SetTip(edit, "\u7F16\u8F91\u6765\u6E90\u6A21\u677F\u4E0E\u6210\u5458\u540D\u79F0");
        edit.Margin = new Thickness(0,0,EditorSpacing.Sm,EditorSpacing.Xs); actions.Children.Add(edit);
        var add = LabeledCommand("\u6DFB\u52A0/\u6062\u590D\u7EC4\u4EF6", "M8 2 V14 M2 8 H14", () => AddMemberComponent(member), compact: true);
        add.Margin = new Thickness(0,0,0,4); actions.Children.Add(add); info.Children.Add(actions);
        foreach (var use in member.Components)
        {
            string id = use.Component.Schema.Id;
            var fields = EntityInspectorCard(use.Component.Name + " · 成员属性", "assembly.component/" + id);
            AddAssemblyValueRows(root, template, node, use, fields);
            var remove = LabeledCommand("\u79FB\u9664\u7EC4\u4EF6", "M3 7 H13 V9 H3 Z", () => ChangeMemberComponent(member, id, false), compact: true);
            remove.HorizontalAlignment = HorizontalAlignment.Right;
            fields.Children.Add(new Border { BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,1,0,0),
                Padding = new Thickness(0,EditorSpacing.Md,0,0), Child = remove });
        }
        var tools = new WrapPanel { Margin = new Thickness(0,EditorSpacing.Lg,0,0) };
        var reset = LabeledCommand("恢复模板值", "M6 2 L1 7 6 12 M1 7 H10 Q15 7 15 13", ResetAssemblyValues);
        reset.Margin = new Thickness(0,0,EditorSpacing.Sm,EditorSpacing.Xs); tools.Children.Add(reset);
        tools.Children.Add(LabeledCommand("打开来源模板", "M6 3 H13 V10 M13 3 L6 10 M9 13 H3 V7", () => OpenAssemblySource(source)));
        _inspector.Children.Add(tools);
        AddAssemblyContext(owner, source);
    }
    private void AddAssemblyValueRows(JsonObject root, JsonObject template, JsonObject member, XysComponentUse use, StackPanel panel)
    {
        string component = use.Component.Schema.Id;
        foreach (var field in use.Component.Fields.Values)
        {
            string id = field.Id;
            var (definition, inherited, value, overridden) = V2FieldValues(root, template, member, component, id);
            var input = EntityValueEditor(root, definition, value, v => SetTemplateValue(component, id, v, false, true));
            var title = field.Name + (overridden ? " *" : "");
            bool structured = EntityCustomType(root, definition)?["fields"] is JsonArray;
            var row = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = EditorSpacing.Xs };
            Place(row, structured ? PropertyText(title, 12, EditorTheme.TextMain, true) : PropertyFormRow(title, input, 74, 12), 0);
            if (overridden)
                Place(row, IconCommand("恢复来源值：" + EntityValueText(root, definition, inherited),
                    "M6 2 L1 7 6 12 M1 7 H10 Q15 7 15 13", () => SetTemplateValue(component, id, null, true, true)), 0, 1);
            panel.Children.Add(row);
            if (structured) panel.Children.Add(input);
        }
    }
    private void ResetAssemblyValues() => Run(() =>
    {
        RequireValidSource();
        if (Member(Root)["overrides"]?["values"] is not JsonObject values || !values.Any(p => p.Value!.AsObject().Count > 0))
        { Status("没有独立属性覆盖值。"); return; }
        ShowForm("恢复模板值", Hint("清除当前成员的属性覆盖，保留组件增删与成员名称。"),
            () => Commit(r => ((JsonObject)Member(r)["overrides"]!).Remove("values")));
    });
    private void AddAssemblyContext(XysTemplate owner, XysTemplate source)
    {
        var context = EntityInspectorCard("复合实体根节点", "assembly.owner");
        context.Children.Add(PropertyFormRow("名称", ReadOnlyValue(owner.Name), 74, 12));
        context.Children.Add(PropertyFormRow("资源 ID", ReadOnlyValue(owner.Id), 74, 12));
        var asset = EntityInspectorCard("表现资产", "assembly.asset");
        var labels = new StackPanel { Spacing = EditorSpacing.Xs, VerticalAlignment = VerticalAlignment.Center };
        labels.Children.Add(PropertyText(source.Representation is null ? "默认实体图标" : "继承来源模板资产", 12, EditorTheme.TextMain));
        labels.Children.Add(PropertyText(source.Name, 11, EditorTheme.TextSub));
        var row = new Grid { ColumnDefinitions = new("40,*"), ColumnSpacing = EditorSpacing.Md };
        Place(row, EntityIconFrame(source,40,30), 0); Place(row, labels, 0, 1); asset.Children.Add(row);
        asset.Children.Add(Command("打开来源模板", () => OpenAssemblySource(source)));
    }
    private void InspectNestedMember(XysTemplate owner, XysMember member)
    {
        _inspector.Children.Clear(); var source = _document.Package.Templates[member.TemplateId];
        _inspector.Children.Add(EntityInspectorHead(member.Name, "只读成员引用", source));
        var info = EntityInspectorCard("引用信息", "assembly.nested");
        info.Children.Add(PropertyFormRow("所属模板", ReadOnlyValue(owner.Name), 74, 12));
        info.Children.Add(PropertyFormRow("来源模板", ReadOnlyValue(source.Name), 74, 12));
        info.Children.Add(PropertyFormRow("稳定 ID", ReadOnlyValue(member.Id), 74, 12));
        info.Children.Add(PropertyFormRow("覆盖值摘要", ReadOnlyValue(MemberOverrideText(Root, owner.Id, member.Id)), 74, 12));
        info.Children.Add(Hint("嵌套引用为只读。修改所属模板会影响它的所有引用。"));
        info.Children.Add(Command("打开所属模板编辑", () => { SelectResource("templates", owner.Id, 3); _field = member.Id; Refresh(false); NavigateSource(); }));
        info.Children.Add(Command("打开来源模板", () => OpenAssemblySource(source)));
    }
}