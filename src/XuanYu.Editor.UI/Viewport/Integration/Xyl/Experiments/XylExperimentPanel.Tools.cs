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
        var bar = Line();
        bar.Children.Add(ExperimentTool("新建实验", "M3 1 H10 L14 5 V15 H3 Z M8 6 V12 M5 9 H11", () => Run(NewExperiment), true));
        bar.Children.Add(ExperimentTool("保存实验 Ctrl+S", "M2 2 H12 L14 4 V14 H2 Z M5 2 V6 H11 V2 M5 14 V9 H11 V14", () => SaveExperiment(), true));
        bar.Children.Add(ExperimentTool("另存为 Ctrl+Shift+S", "M2 2 H11 V7 M2 2 V14 H8 M5 5 H8 M11 9 V15 M8 12 H14", () => SaveExperiment(true), true));
        bar.Children.Add(ExperimentTool("导入实验工程 JSON / ZIP", "M2 3 H7 L9 5 H14 V13 H2 Z M8 4 V10 M5 7 L8 10 L11 7", ImportExperimentProject, true));
        bar.Children.Add(ExperimentTool("导出实验工程 JSON / ZIP", "M2 3 H7 L9 5 H14 V13 H2 Z M8 10 V4 M5 7 L8 4 L11 7", ExportExperimentProject, true));
        bar.Children.Add(EditorContainerLayout.Divider());
        bar.Children.Add(ExperimentTool("对象", "M8 2 V14 M2 8 H14", () => Run(() => Pick(false)), accent: XylExperimentPalette.Object.Accent));
        bar.Children.Add(ExperimentTool("模型", "M8 2 V14 M2 8 H14", () => Run(() => Pick(true)), accent: XylExperimentPalette.Model.Accent));
        bar.Children.Add(ExperimentTool("添加选中项", "M2 3 H7 L9 5 H14 V13 H2 Z M8 6 V12 M5 9 H11", () => Run(AddSelected)));
        bar.Children.Add(EditorContainerLayout.Divider());
        bar.Children.Add(ExperimentTool("撤销", "M6 2 L1 7 6 12 M1 7 H10 Q15 7 15 13", () => Run(() => Edit(() => _session.History(false))), true));
        bar.Children.Add(ExperimentTool("重做", "M10 2 L15 7 10 12 M15 7 H6 Q1 7 1 13", () => Run(() => Edit(() => _session.History(true))), true));
        bar.Children.Add(EditorContainerLayout.Divider());
        bar.Children.Add(ExperimentTool("运行", "M4 2 L14 8 L4 14 Z", Start, accent: XylExperimentPalette.Experiment.Accent));
        bar.Children.Add(ExperimentTool("取消", "M4 4 H12 V12 H4 Z", () => _running?.Cancel()));
        bar.Children.Add(EditorContainerLayout.Divider());
        _tableMode = ButtonFor("表格", () => SwitchNodes(false)); _nodeMode = ButtonFor("网格", () => SwitchNodes(true));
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
        bar.Children.Add(ExperimentTool("应用设置", "M3 8 L6 11 L13 4", () => Run(ApplySettings)));
        _summary.FontWeight = FontWeight.SemiBold; _summary.Foreground = EditorTheme.TextMain;
        _summary.VerticalAlignment = VerticalAlignment.Center; _summary.TextTrimming = TextTrimming.CharacterEllipsis;
        var toggle = ButtonFor("高级设置", () => bar.IsVisible = !bar.IsVisible);
        var progress = new Grid { ColumnDefinitions = new("*,Auto,72,Auto,Auto"), ColumnSpacing = 5, Margin = new Thickness(5, 3) };
        _progressText.VerticalAlignment = VerticalAlignment.Center; _progressText.Foreground = EditorTheme.TextSub;
        _progress.VerticalAlignment = VerticalAlignment.Center; _progress.Foreground = XylExperimentPalette.Experiment.Accent;
        _progress.Height = 6;
        Place(progress, _summary, 0, 0); Place(progress, _progressText, 0, 1);
        Place(progress, _progress, 0, 2); Place(progress, toggle, 0, 3); Place(progress, BuildWorkspaceModes(), 0, 4);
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
        if (!model && (node.IsDirectory || !Path.GetExtension(node.Path).Equals(".xylobj", StringComparison.OrdinalIgnoreCase)))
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
    private void WireDrop()
    {
        DragDrop.SetAllowDrop(this, true);
        DragDrop.AddDragOverHandler(this, (_, e) =>
        { e.DragEffects = _commands?.MathModelDragPath(e.DataTransfer) is not null || _commands?.ExperimentObjectDragPath(e.DataTransfer) is not null ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; });
        DragDrop.AddDropHandler(this, (_, e) =>
        {
            e.Handled = true; e.DragEffects = DragDropEffects.None;
            Run(() => { if (_localModelEditor is not null) return; if (_commands?.MathModelDragPath(e.DataTransfer) is { } m) AddMaterial(m, true);
                else if (_commands?.ExperimentObjectDragPath(e.DataTransfer) is { } o) AddMaterial(o, false); else return;
                e.DragEffects = DragDropEffects.Copy; });
        });
    }
    private void Preview()
    {
        if (_session.State.Models.Length == 0) { _summary.Text = "请添加数学模型；对象可选。"; return; }
        try { var plan = _session.Plan(); _summary.Text = $"{plan.Preview.Count} 组材料 · 预计 {plan.PlannedRuns} 次计算"; }
        catch (Exception e) { _summary.Text = "配置无效：" + e.Message; }
    }
}