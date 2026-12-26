using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private readonly Button[] _sectionButtons = new Button[4];
    private readonly ContentControl _sectionContent = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch };
    private Control[] _sections = [];
    private Control BuildTableSections()
    {
        _sections =
        [
            RowSection("输入参数", _inputRows, false, () => AddRow(false)),
            RowSection("自由公式", _formulaRows, true, () => AddRow(true)),
            XylWorkspaceVisuals.Pane("模型引用", "Types/code", _referenceRows,
                XylWorkspaceVisuals.Math(XylMathNodeKind.Reference), GraphButton("添加引用", EditorIconPaths.Reference, PickMathReference)),
            XylWorkspaceVisuals.Pane("公开输出", "Types/data", _outputRows, XylWorkspaceVisuals.Math(XylMathNodeKind.Output))
        ];
        var tabs = new Grid { ColumnDefinitions = new("*,*,*,*"), ColumnSpacing = 5 };
        string[] names = ["输入参数", "自由公式", "模型引用", "公开输出"];
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            var button = GraphButton(names[i], () => SetSection(index));
            button.HorizontalAlignment = HorizontalAlignment.Stretch; button.HorizontalContentAlignment = HorizontalAlignment.Center;
            _sectionButtons[i] = button; Place(tabs, button, 0, i);
        }
        SetSection(0);
        return new StackPanel { Spacing = 5, Children = { tabs, _sectionContent } };
    }
    private void SetSection(int index)
    {
        _sectionContent.Content = _sections[index];
        for (int i = 0; i < _sectionButtons.Length; i++) TopToolRow.Paint(_sectionButtons[i], i == index);
    }
    private Control ReferenceRow(string alias, Guid id)
    {
        var label = new TextBlock { Text = alias + " · " + id.ToString("D"), Margin = new Thickness(8, 4),
            Foreground = XylExperimentPalette.Model.Accent };
        var names = XylMathGraph.Build(_session.Definition).Nodes.Where(n => n.Aliases.Contains(alias))
            .Select(n => n.Name).ToHashSet(StringComparer.Ordinal);
        var calls = _session.Definition.Formulas.Where(f => names.Contains(f.Name)).ToArray();
        var row = new StackPanel { Children = { label } };
        foreach (var call in calls)
        {
            var item = _formulas.First(f => f.Identifier == call.Name);
            row.Children.Add(GraphButton(call.Name + " · " + call.Expression, () => EditFormula(item)));
        }
        return row;
    }
    private void PickMathReference()
    {
        RequireSource(); var resources = ResourcesOfModel;
        var paths = resources.XylModelFiles().Where(p => resources.ReadIdentity(p) != _session.AssetId).ToArray();
        if (paths.Length == 0) throw new InvalidOperationException("没有其他模型资产。");
        var choice = EditorAssetChoices.Create(paths.Select(p =>
            (Path.GetFileNameWithoutExtension(p), (string?)Path.GetRelativePath(resources.Project.RootPath, p))));
        choice.MinWidth = 300;
        _dialog("添加模型引用", choice, () => Run(() =>
        {
            if (!ReferenceEquals(_resources, resources) || choice.SelectedIndex < 0)
                throw new InvalidOperationException("请选择当前项目中的模型。");
            AddReference(paths[choice.SelectedIndex]);
        }));
    }
    private void WireModelCommit(TextBox box)
    {
        box.KeyDown += (_, e) => { if (e.Key == Key.Enter) { ApplyTable(); e.Handled = true; } };
        box.LostFocus += (_, _) => { if (HasPendingNames) ApplyTable(); };
    }
}