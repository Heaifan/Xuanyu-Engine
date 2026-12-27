using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private Control BuildTools()
    {
        var bar = Line(); bar.Spacing = EditorSpacing.Xs;
        bar.Children.Add(XylWorkspaceVisuals.Command("新建实验", EditorIconPaths.NewFile, () => Run(NewExperiment), true, "新建"));
        bar.Children.Add(XylWorkspaceVisuals.Command("保存实验 Ctrl+S", EditorIconPaths.Save, () => SaveExperiment(), true, "保存"));
        bar.Children.Add(XylWorkspaceVisuals.Command("另存为", EditorIconPaths.SaveAs, () => SaveExperiment(true), true));
        bar.Children.Add(ExperimentTool("导入实验工程 JSON / ZIP", EditorIconPaths.Import, ImportExperimentProject, toolbar: true));
        bar.Children.Add(ExperimentTool("导出实验工程 JSON / ZIP", EditorIconPaths.Export, ExportExperimentProject, toolbar: true));
        bar.Children.Add(EditorContainerLayout.Divider());
        bar.Children.Add(ExperimentTool("对象", EditorIconPaths.Add, () => Run(() => Pick(false)), accent: XylExperimentPalette.Object.Accent));
        bar.Children.Add(ExperimentTool("模型", EditorIconPaths.Add, () => Run(() => Pick(true)), accent: XylExperimentPalette.Model.Accent));
        bar.Children.Add(ExperimentTool("添加选中项", "M2 3 H7 L9 5 H14 V13 H2 Z M8 6 V12 M5 9 H11", () => Run(AddSelected)));
        bar.Children.Add(EditorContainerLayout.Divider());
        bar.Children.Add(XylWorkspaceVisuals.Command("撤销", EditorIconPaths.Undo, () => Run(() => Edit(() => _session.History(false)))));
        bar.Children.Add(XylWorkspaceVisuals.Command("重做", EditorIconPaths.Redo, () => Run(() => Edit(() => _session.History(true)))));
        bar.Children.Add(EditorContainerLayout.Divider());
        bar.Children.Add(ExperimentTool("运行", EditorIconPaths.Play, Start, accent: XylExperimentPalette.Experiment.Accent));
        bar.Children.Add(ExperimentTool("取消", EditorIconPaths.Stop, () => _running?.Cancel()));
        bar.Children.Add(EditorContainerLayout.Divider());
        _tableMode = XylWorkspaceVisuals.ModeButton("表格", () => SwitchNodes(false)); _nodeMode = XylWorkspaceVisuals.ModeButton("网格", () => SwitchNodes(true));
        _tableMode.Height = _tableMode.MinHeight = _nodeMode.Height = _nodeMode.MinHeight = 28;
        bar.Children.Add(_tableMode); bar.Children.Add(_nodeMode); TopToolRow.Paint(_tableMode, true);
        return bar;
    }
    private readonly StackPanel _advancedSettings = Line();
    private Control BuildSettings()
    {
        var bar = _advancedSettings; bar.IsVisible = false;
        foreach (var (label, field) in new[] { ("种子", _seed), ("重复", _repeats), ("预算", _budget) })
        {
            field.Width = label == "重复" ? 56 : 80; field.MinWidth = 0; field.Height = 28; field.MinHeight = 0;
            bar.Children.Add(Label(label)); bar.Children.Add(field);
            field.KeyDown += (_, e) => { if (e.Key == Key.Enter) Run(ApplySettings); };
        }
        bar.Children.Add(ExperimentTool("应用设置", EditorIconPaths.CheckMark, () => Run(ApplySettings)));
        _summary.FontWeight = FontWeight.SemiBold; _summary.Foreground = EditorTheme.TextMain;
        _summary.VerticalAlignment = VerticalAlignment.Center; _summary.TextTrimming = TextTrimming.CharacterEllipsis;
        var toggle = ButtonFor("高级设置", () => bar.IsVisible = !bar.IsVisible);
        var progress = new Grid { ColumnDefinitions = new("*,Auto,72,Auto"), RowDefinitions = new("Auto,Auto"), ColumnSpacing = 5, Margin = new Thickness(5, 3) };
        _progressText.VerticalAlignment = VerticalAlignment.Center; _progressText.Foreground = EditorTheme.TextSub;
        _progress.VerticalAlignment = VerticalAlignment.Center; _progress.Foreground = XylExperimentPalette.Experiment.Accent;
        _progress.Height = 6;
        Place(progress, _summary, 0, 0); Place(progress, _progressText, 0, 1);
        Place(progress, _progress, 0, 2); Place(progress, toggle, 0, 3); var modes = BuildWorkspaceModes(); Grid.SetColumnSpan(modes, 4); Place(progress, modes, 0, 0);
        Grid.SetRow(_summary, 1); Grid.SetRow(_progressText, 1); Grid.SetRow(_progress, 1); Grid.SetRow(toggle, 1);
        return new Border { Margin = new Thickness(0, 0, 0, 6), BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(1), CornerRadius = EditorControlStyles.Radius, Background = XylExperimentPalette.Zebra,
            Child = new StackPanel { Children = { progress, bar } } };
    }
    private void ApplySettings()
    {
        if (!int.TryParse(_seed.Text, out int seed) || !int.TryParse(_repeats.Text, out int repeats) ||
            !int.TryParse(_budget.Text, out int budget)) throw new FormatException("种子、重复及预算须为整数。");
        Edit(() => _session.Configure(seed, repeats, budget));
    }
    private void AddSelected()
    {
        if (_commands?.SelectedNode is not { } node) throw new InvalidOperationException("请在 LEFT 选择对象或模型。");
        bool model = ProjectResourceTypes.IsXylModel(node.Kind);
        if (!model && node.Kind != ProjectResourceKind.XylObject)
            throw new InvalidOperationException("请选择 XYL 对象或模型资产。");
        AddMaterial(node.Path, model);
    }
    private void AddMaterial(string path, bool model)
    {
        var before = _session.State;
        try
        {
            var resources = _resources ?? throw new InvalidOperationException("请先打开项目。");
            Edit(() => { if (model) _session.AddModel(resources, path); else _session.AddObject(resources, path); });
        }
        catch (Exception error) { SetOperationNotice("导入失败：" + error.Message, error: true); throw; }
        RevealWorkspaceMaterials(); string name = Path.GetFileNameWithoutExtension(path), kind = model ? "模型" : "对象";
        bool duplicate = ReferenceEquals(before, _session.State);
        SetOperationNotice(duplicate ? $"{kind}已存在：{name} · 未重复导入" : $"{kind}导入成功：{name}", neutral: duplicate);
    }
    private void Preview()
    {
        if (_session.State.Models.Length == 0) { _summary.Text = "请添加数学模型；对象可选。"; return; }
        try { var plan = _session.Plan(); _summary.Text = $"{plan.Preview.Count} 组材料 · 预计 {plan.PlannedRuns} 次计算"; }
        catch (Exception e) { _summary.Text = "配置无效：" + e.Message; }
    }
}