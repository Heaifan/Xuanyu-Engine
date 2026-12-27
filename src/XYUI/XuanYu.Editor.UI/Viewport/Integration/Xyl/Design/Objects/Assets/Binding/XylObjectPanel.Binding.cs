using Avalonia;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;
using Avalonia.Controls;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private readonly Dictionary<(Guid Object, Guid Property), string> _boundDisplayTypes = [];
    private string DisplayPropertyType(Guid id, Guid key, bool boolean) =>
        Bound(id) && _boundDisplayTypes.TryGetValue((id, key), out var type) ? type : boolean ? "boolean" : "float64";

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
        var choice = EditorAssetChoices.Create(templates.Select(a => (Path.GetFileNameWithoutExtension(a.Name), (string?)Path.GetRelativePath(resources.Project.RootPath, a.SourcePath))));
        var name = new TextBox { Text = Path.GetFileNameWithoutExtension(templates[0].Name) };
        choice.SelectionChanged += (_, _) =>
        {
            if (choice.SelectedIndex < 0) return;
            name.Text = Path.GetFileNameWithoutExtension(templates[choice.SelectedIndex].Name);
        };
        commands.ShowPrompt("绑定 XYS 对象", "选择实体模板及 XYL 对象名称。",
            new StackPanel { Spacing = EditorSpacing.InspectorRowGap, Children = { choice, name } }, "绑定", () =>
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

    private void RenderBoundObject(XuanYu.Core.Xyl.XylExperimentObject obj, string search)
    {
        Guid id = obj.Id;
        bool match = obj.Name.Contains(search, StringComparison.OrdinalIgnoreCase);
        IReadOnlyList<XylBoundField> fields;
        try { fields = _context!.Resources!.ReadXylBoundFields(_objects.Get(id).XysTemplateId!.Value); }
        catch (Exception error) { ObjectRow(obj); _rows.Children.Add(Caption("来源解析失败：" + error.Message)); return; }
        foreach (var field in fields) _boundDisplayTypes[(id, field.Id)] = field.Type;
        if (search.Length == 0 && !_expanded.Contains(id)) { ObjectRow(obj); return; }
        if (match) search = "";
        var matches = fields.Where(f => f.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
            f.Component.Contains(search, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (!match && matches.Length == 0) return;
        ObjectRow(obj);
        var groups = matches.GroupBy(f => f.Component).ToArray();
        foreach (var group in groups)
        {
            var body = new StackPanel();
            var title = Caption(group.Key.Split(" · ", 2)[0]);
            title.FontWeight = FontWeight.SemiBold;
            var heading = new Grid { ColumnDefinitions = new("*,Auto"), Background = XylExperimentPalette.Zebra };
            var name = new Grid { ColumnDefinitions = new("20,*"), Children = { LeftSvgIcon.Create("Types/blocks", 14) } };
            Cell(name, title, 1); Cell(heading, GuidedName(name, group == groups[^1]), 0); Cell(heading, Caption($"组件 · {group.Count()} 项"), 1);
            ToolTip.SetTip(heading, group.Key);
            body.Children.Add(heading);
            _rows.Children.Add(ComponentFrame(body));
            foreach (var field in group)
            {
                var grid = Cells();
                Cell(grid, GuidedName(Caption(field.Name), field == group.Last(), 2, group != groups[^1]), 0); Cell(grid, Caption(field.Display), 2);
                Cell(grid, Caption(field.Unit), 3); Cell(grid, Caption(field.Type), 1);
                if (field != group.Last()) AddPropertyDivider(grid, 2);
                if (field.Value.HasValue && _objects.Get(id).Properties.Any(p => p.Id == field.Id)) Append(grid, id, field.Id, body);
                else
                {
                    ToolTip.SetTip(grid, "此类型仅展示，不参与 XYL 运算 · " + field.Description);
                    body.Children.Add(new Border { Padding = new Thickness(EditorSpacing.Micro, 0, 0, 0), MinHeight = 28, Child = grid });
                }
            }
        }
    }
    private static Grid ComponentFrame(StackPanel body)
    {
        var outline = new Border { Margin = new Thickness(EditorSpacing.Xl, 0, 0, 0),
            BorderBrush = XylExperimentPalette.GridLine, BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(3), IsHitTestVisible = false };
        return new Grid { Margin = new Thickness(0, EditorSpacing.Micro, 0, EditorSpacing.Xs), Children = { body, outline } };
    }
}