using Avalonia.Controls;
using System.Globalization;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void AddTemplateComponent() => Run(() =>
    {
        RequireValidSource(); string templateId = _resource;
        var ids = _document.Package.Templates[templateId].Components.Select(c => c.Component.Schema.Id).ToHashSet();
        ChooseComponent(ids, id =>
        {
            _document.Edit(root => XysTemplateEdits.Attach(XysResourceEdits.Resource(root, "templates", templateId), id));
            SelectAttachedComponent(id);
        }, () => NewResource("components", save: node =>
        {
            _document.Edit(root => XysV2Edits.CreateAndAttachComponent(root, templateId, node));
            SelectAttachedComponent(XysResourceEdits.Id(node));
        }));
    });
    private void RemoveTemplateComponent() => Run(() =>
    {
        RequireValidSource(); if (_field.Length == 0) return; string id = _field;
        ShowForm("移除模板组件", Hint("移除组件及其模板覆盖值。"), () =>
        {
            _document.Edit(root => { var list = Template(root)["components"]!.AsArray(); list.Remove(XysTemplateEdits.Use(list, id)); });
            _field = _v2Field = ""; Refresh(true); AutoSave();
        });
    });
    private void MoveTemplateComponent(int delta)
    {
        if (_field.Length == 0) return;
        Commit(root => { var list = Template(root)["components"]!.AsArray(); var use = XysTemplateEdits.Use(list, _field);
            int from = list.IndexOf(use), to = Math.Clamp(from + delta, 0, list.Count - 1);
            if (from != to) { list.RemoveAt(from); list.Insert(to, use); } });
    }
    private void ChooseComponent(HashSet<string> excluded, Action<string> apply, Action? create = null)
    {
        var entries = _document.Package.Components.Where(p => !excluded.Contains(p.Key))
            .Select(p => (Id: p.Key, Label: p.Value.Name + " · " + p.Key)).ToArray();
        ChooseContextResource("选择组件", entries, apply, create, "＋ 新建组件…",
            "没有可添加的组件，请先创建组件定义。");
    }
    private void EditMember(bool adding, bool batch = true) => Run(() =>
    {
        RequireValidSource(); if (!adding && _field.Length == 0) return;
        var member = adding ? null : Member(Root);
        var templates = _document.Package.Templates.Values.Where(t => t.Id != _resource).ToArray();
        if (templates.Length == 0) { Status("请先创建其他模板。"); return; }
        var choice = new ComboBox { ItemsSource = templates.Select(t => t.Name + " · " + t.Id).ToArray(), SelectedIndex = adding ? 0 : Array.FindIndex(templates, t => t.Id == member!["template"]!.GetValue<string>()) };
        var name = new TextBox { Text = adding ? templates[0].Name : ResourceName(member!), MinWidth = 280 };
        var count = new TextBox { Text = "1" };
        var body = new StackPanel { Spacing = 4 }; AddInput(body, "来源模板", choice); AddInput(body, "成员名称", name);
        if (adding && batch) AddInput(body, "批量添加数量（每个独立 ID）", count);
        if (adding) choice.SelectionChanged += (_, _) => { if (choice.SelectedIndex >= 0) name.Text = templates[choice.SelectedIndex].Name; };
        ShowForm(adding ? (batch ? "批量添加成员" : "添加成员") : "编辑成员", body, () =>
        {
            int number = adding && batch ? int.Parse(count.Text ?? "", CultureInfo.InvariantCulture) : 1; string source = templates[choice.SelectedIndex].Id;
            string id = _field;
            _document.Edit(root =>
            {
                if (adding) id = XysV2Edits.AddMembers(Template(root), source, name.Text ?? "", number);
                else { var item = Member(root); item["template"] = source; item["name"] = name.Text ?? ""; }
            });
            _field = id; Refresh(true); AutoSave();
        });
    });
    private void CopyTemplateMember()
    {
        if (_field.Length == 0) return;
        string id = _field;
        Commit(root => { var copy = XysResourceEdits.Copy(Member(root)); Template(root)["members"]!.AsArray().Add(copy); id = XysResourceEdits.Id(copy); });
        _field = id; Refresh(false); NavigateSource();
    }
    private void MoveTemplateMember(int delta)
    { if (_field.Length > 0) Commit(root => XysResourceEdits.Move(Template(root)["members"]!.AsArray(), _field, delta)); }
    private void RemoveTemplateMember() => Run(() =>
    {
        RequireValidSource(); if (_field.Length == 0) return; string id = _field;
        ShowForm("移除成员", Hint("删除该成员及独立覆盖值。"), () =>
        { _document.Edit(root => XysResourceEdits.Remove(Template(root)["members"]!.AsArray(), id)); _field = ""; Refresh(true); AutoSave(); });
    });
}