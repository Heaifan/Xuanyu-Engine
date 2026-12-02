using Avalonia.Controls;
using System.Globalization;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void AddTemplateComponent() => Run(() =>
    {
        RequireValidSource(); var ids = _document.Package.Templates[_resource].Components.Select(c => c.Component.Schema.Id).ToHashSet();
        ChooseComponent(ids, id => { _document.Edit(root => XysTemplateEdits.Attach(Template(root), id)); _field = id; Refresh(true); AutoSave(); });
    });
    private void RemoveTemplateComponent() => Run(() =>
    {
        RequireValidSource(); if (_field.Length == 0) return; string id = _field;
        ShowForm("移除模板组件", Hint("移除组件及其模板覆盖值。"), () =>
        {
            _document.Edit(root => { var list = Template(root)["components"]!.AsArray(); list.Remove(XysTemplateEdits.Use(list, id)); });
            _field = ""; Refresh(true); AutoSave();
        });
    });
    private void MoveTemplateComponent(int delta)
    {
        if (_field.Length == 0) return;
        Commit(root => { var list = Template(root)["components"]!.AsArray(); var use = XysTemplateEdits.Use(list, _field);
            int from = list.IndexOf(use), to = Math.Clamp(from + delta, 0, list.Count - 1);
            if (from != to) { list.RemoveAt(from); list.Insert(to, use); } });
    }
    private void ChooseComponent(HashSet<string> excluded, Action<string> apply)
    {
        var entries = _document.Package.Components.Where(p => !excluded.Contains(p.Key)).ToArray();
        if (entries.Length == 0) { Status("没有可添加的组件，请先创建组件定义。"); return; }
        var choice = new ComboBox { ItemsSource = entries.Select(p => p.Value.Name + " · " + p.Key).ToArray(), SelectedIndex = 0, MinWidth = 250 };
        ShowForm("选择组件", choice, () => apply(entries[choice.SelectedIndex].Key));
    }
    private void EditMember(bool adding) => Run(() =>
    {
        RequireValidSource(); if (!adding && _field.Length == 0) return;
        var member = adding ? null : Member(Root);
        var templates = _document.Package.Templates.Values.Where(t => t.Id != _resource).ToArray();
        if (templates.Length == 0) { Status("请先创建其他模板。"); return; }
        var choice = new ComboBox { ItemsSource = templates.Select(t => t.Name + " · " + t.Id).ToArray(), SelectedIndex = adding ? 0 : Array.FindIndex(templates, t => t.Id == member!["template"]!.GetValue<string>()) };
        var name = new TextBox { Text = adding ? templates[0].Name : ResourceName(member!), MinWidth = 280 };
        var count = new TextBox { Text = (member?["count"]?.GetValue<int>() ?? 1).ToString(CultureInfo.InvariantCulture) };
        var body = new StackPanel { Spacing = 4 }; AddInput(body, "来源模板", choice); AddInput(body, "成员名称", name); AddInput(body, "数量", count);
        if (adding) choice.SelectionChanged += (_, _) => { if (choice.SelectedIndex >= 0) name.Text = templates[choice.SelectedIndex].Name; };
        ShowForm(adding ? "添加成员" : "编辑成员", body, () =>
        {
            int number = int.Parse(count.Text ?? "", CultureInfo.InvariantCulture); string source = templates[choice.SelectedIndex].Id;
            string id = _field;
            _document.Edit(root =>
            {
                if (adding) id = XysResourceEdits.Id(XysTemplateEdits.AddMember(Template(root), source, name.Text ?? "", number));
                else { var item = Member(root); item["template"] = source; item["name"] = name.Text ?? ""; item["count"] = number; }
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
        ShowForm("移除成员", Hint("删除该成员槽位及独立覆盖值。"), () =>
        { _document.Edit(root => XysResourceEdits.Remove(Template(root)["members"]!.AsArray(), id)); _field = ""; Refresh(true); AutoSave(); });
    });
}