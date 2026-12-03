using Avalonia;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void RefreshRows(JsonObject root)
    {
        _rows.Children.Clear(); var selected = Selected(root);
        bool detailed = selected is not null && (_section is "properties" or "components" or "types" or "templates");
        _heading.IsVisible = !detailed;
        _rows.Margin = detailed ? new Thickness(15, 10, 15, 12) : new Thickness(0);
        _heading.Text = selected is null ? "请选择资源" : ResourceName(selected) + " · " + _resource;
        if (selected is null)
        {
            _rows.Children.Add(Hint("从左侧选择资源，或创建新的空白定义。"));
            if (_section == "properties") _rows.Children.Add(Command("自定义值类型", () => NewResource("types")));
            return;
        }
        if (_section == "templates") { RefreshTemplateRows(selected); return; }
        if (_section == "properties") { ShowV2Property(selected); return; }
        if (_section == "components") { ShowV2Component(root, selected); return; }
        ShowValueType(selected);
    }
    private JsonArray EntryList(JsonObject root)
    { var resource = XysResourceEdits.Resource(root, _section, _resource); return resource[Entries(resource)]!.AsArray(); }
    private void AddEntry() => Run(() =>
    {
        RequireValidSource(); if (_resource.Length == 0 || _mode > 1) return;
        var resource = Selected(Root)!; string key = Entries(resource);
        ShowEntryForm(key == "members" ? XysResourceEdits.NewMember(resource[key]!.AsArray()) : XysResourceEdits.NewField(), key, true);
    });
    private void EditEntry() => Run(() =>
    {
        RequireValidSource(); if (_field.Length == 0) return;
        var resource = Selected(Root)!; string key = Entries(resource);
        ShowEntryForm(XysResourceEdits.Find(resource[key]!.AsArray(), _field), key, false);
    });
    private void MoveEntry(int delta) { if (_field.Length > 0) Commit(root => XysResourceEdits.Move(EntryList(root), _field, delta)); }
    private void CopyEntry() => Commit(root =>
    {
        var list = EntryList(root); var old = XysResourceEdits.Find(list, _field); var copy = XysResourceEdits.Copy(old);
        if (old.ContainsKey("value")) copy["value"] = XysResourceEdits.NewMember(list)["value"]!.DeepClone();
        list.Add(copy); _field = XysResourceEdits.Id(copy);
    });
    private void DeleteEntry() => Run(() =>
    {
        RequireValidSource(); if (_field.Length == 0) return;
        string id = _field;
        ShowForm("删除字段 / 成员", Hint("确认删除？现有模板引用和默认值将重新校验。"), () =>
        { _document.Edit(root => XysResourceEdits.Remove(EntryList(root), id)); _field = ""; Refresh(true); AutoSave(); });
    });
}