using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private Button _referenceToggle = null!;
    private Control BuildReferenceSection()
    {
        _referenceRows.IsVisible = false;
        _referenceToggle = GraphButton("展开 (0)", () =>
        {
            _referenceRows.IsVisible = !_referenceRows.IsVisible;
            RefreshReferenceHeading();
        });
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs,
            Children = { _referenceToggle, GraphButton("添加引用", EditorIconPaths.Reference, () =>
            {
                _referenceRows.IsVisible = true; RefreshReferenceHeading(); PickMathReference();
            }) } };
        return XylWorkspaceVisuals.Pane("模型引用", "Types/code", _referenceRows,
            XylWorkspaceVisuals.Math(XylMathNodeKind.Reference), actions);
    }
    private void RefreshReferenceHeading() =>
        _referenceToggle.Content = (_referenceRows.IsVisible ? "收起" : "展开") + $" ({_session.Definition.References.Count})";

    private Control BuildTableSections()
    {
        return new StackPanel { Spacing = EditorSpacing.Xs, Children =
        {
            RowSection("输入参数", _inputRows, false, () => AddRow(false)),
            RowSection("自由公式", _formulaRows, true, () => AddRow(true)),
            BuildReferenceSection(),
            XylWorkspaceVisuals.Pane("公开输出", "Types/data", _outputRows, XylWorkspaceVisuals.Math(XylMathNodeKind.Output))
        }};
    }
    private Control ReferenceRow(string alias, Guid id)
    {
        var label = new TextBlock { Text = alias + " · " + id.ToString("D"), Margin = new Thickness(EditorSpacing.Md, EditorSpacing.Xs),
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