using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void RefreshRows(JsonObject root)
    {
        _rows.Children.Clear(); var selected = Selected(root);
        _heading.Text = selected is null ? "请选择资源" : ResourceName(selected) + " · " + _resource;
        if (selected is null) { _rows.Children.Add(Hint("从左侧选择资源，或创建新的空白定义。")); return; }
        if (_section == "templates") { RefreshTemplateRows(selected); return; }
        if (_section == "relationTypes") { _rows.Children.Add(Hint("关系绑定编辑将在下一轮开放。")); return; }
        string key = Entries(selected); var list = selected[key]!.AsArray();
        _rows.Children.Add(Actions(("+", "添加字段或枚举成员", AddEntry), ("✎", "编辑选中项", EditEntry),
            ("↑", "上移", () => MoveEntry(-1)), ("↓", "下移", () => MoveEntry(1)), ("−", "删除", DeleteEntry)));
        _rows.Children.Add(Row(key == "members" ? ["名称", "成员 ID", "枚举值"] : ["名称", "数据类型", "默认值"]));
        foreach (var item in list.OfType<JsonObject>())
        {
            string id = XysResourceEdits.Id(item);
            var button = Command("", () => { _field = id; Refresh(false); NavigateSource(); }, id);
            button.Content = Row(key == "members" ? [ResourceName(item), id, item["value"]!.ToJsonString()] :
                [ResourceName(item), DisplayJson(item["type"]), DisplayJson(item["default"])]);
            button.HorizontalAlignment = HorizontalAlignment.Stretch; button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            TopToolRow.Paint(button, _field == id);
            button.ContextMenu = new ContextMenu { ItemsSource = new[] {
                Menu("编辑 / 重命名", () => { _field = id; EditEntry(); }),
                Menu("复制", () => { _field = id; CopyEntry(); }),
                Menu("上移", () => { _field = id; MoveEntry(-1); }),
                Menu("下移", () => { _field = id; MoveEntry(1); }),
                Menu("删除", () => { _field = id; DeleteEntry(); }) } };
            _rows.Children.Add(button);
        }
        if (!list.Any(n => XysResourceEdits.Id(n!) == _field)) _field = "";
    }
    private static Control Row(string[] values)
    {
        var grid = new Grid { ColumnDefinitions = new("*,*,*") };
        for (int i = 0; i < values.Length; i++)
        { var label = Hint(values[i]); label.TextWrapping = Avalonia.Media.TextWrapping.NoWrap; label.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis;
          Place(grid, label, 0, i); ToolTip.SetTip(label, values[i]); }
        return grid;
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