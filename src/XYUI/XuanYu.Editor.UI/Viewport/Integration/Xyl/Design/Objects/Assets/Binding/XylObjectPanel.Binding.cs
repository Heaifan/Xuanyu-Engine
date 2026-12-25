using Avalonia.Controls;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private bool Bound(Guid id) => !_experimentCopy && _objects.Get(id).XysTemplateId.HasValue;
    private void RequireEditable(Guid id)
    {
        if (Bound(id)) throw new InvalidOperationException("绑定对象只读，请在 XYS 编辑来源实体。");
    }

    private void AddBoundObject()
    {
        RequireObjectClean();
        var assets = RequireAssets();
        var resources = _context!.Resources!;
        var commands = _assetCommands ?? throw new InvalidOperationException("资源浏览器未接入。");
        var templates = resources.DiscoverAssets().Where(a => a.Kind == ProjectAssetKind.XysTemplate && a.Id is not null).ToArray();
        if (templates.Length == 0) throw new InvalidOperationException("项目没有可绑定的 XYS 实体模板。");
        var choice = new ComboBox { ItemsSource = templates.Select(a => Path.GetFileNameWithoutExtension(a.Name)).ToArray(), SelectedIndex = 0 };
        EditorSelectionStyles.ApplyCombo(choice);
        ToolTip.SetTip(choice, templates[0].SourcePath);
        var name = new TextBox { Text = Path.GetFileNameWithoutExtension(templates[0].Name) };
        choice.SelectionChanged += (_, _) =>
        {
            if (choice.SelectedIndex < 0) return;
            name.Text = Path.GetFileNameWithoutExtension(templates[choice.SelectedIndex].Name);
            ToolTip.SetTip(choice, templates[choice.SelectedIndex].SourcePath);
        };
        commands.ShowPrompt("绑定 XYS 对象", "选择实体模板及 XYL 对象名称。",
            new StackPanel { Spacing = 8, Children = { choice, name } }, "绑定", () =>
            {
                if (!ReferenceEquals(_assets, assets)) throw new InvalidOperationException("当前项目已改变。");
                RequireObjectClean();
                if (choice.SelectedIndex < 0) throw new InvalidOperationException("请选择实体模板。");
                string title = (name.Text ?? "").Trim();
                var item = new XuanYu.Core.Xyl.XylExperimentObject(Guid.NewGuid(), title, [])
                    { XysTemplateId = Guid.Parse(templates[choice.SelectedIndex].Id!) };
                string path = resources.CreateXylObject(title, item);
                Guid id = assets.Open(path); _expanded.Add(id); _search.Text = "";
                Select(id, null); RenderRows(); Inspect(); FinishAssetSave(path);
            }, this);
    }

    private void RenderBoundRows(Guid id)
    {
        IReadOnlyList<XylBoundField> fields;
        try { fields = _context!.Resources!.ReadXylBoundFields(_objects.Get(id).XysTemplateId!.Value); }
        catch (Exception error) { _rows.Children.Add(Caption("来源解析失败：" + error.Message)); return; }
        string search = _search.Text ?? "";
        if (_objects.Get(id).Name.Contains(search, StringComparison.OrdinalIgnoreCase)) search = "";
        foreach (var group in fields.GroupBy(f => f.Component))
        {
            var visible = group.Where(f => f.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                group.Key.Contains(search, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (visible.Length == 0) continue;
            _rows.Children.Add(Caption(group.Key));
            foreach (var field in visible)
            {
                var grid = Cells();
                Cell(grid, Caption(field.Name), 0); Cell(grid, Caption(field.Display), 2);
                Cell(grid, Caption(field.Unit), 3); Cell(grid, Caption(field.Type), 1);
                if (field.Value.HasValue && _objects.Get(id).Properties.Any(p => p.Id == field.Id)) Append(grid, id, field.Id);
                else
                {
                    ToolTip.SetTip(grid, "此类型仅展示，不参与 XYL 运算 · " + field.Description);
                    _rows.Children.Add(grid);
                }
            }
        }
    }
}