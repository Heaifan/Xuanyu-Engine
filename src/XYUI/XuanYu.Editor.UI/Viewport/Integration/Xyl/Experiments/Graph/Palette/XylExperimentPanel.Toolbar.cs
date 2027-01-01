using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private Control BuildTools()
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
        bar.Children.Add(MenuTool("实验文件", EditorIconPaths.NewFile,
            ("新建实验", () => NewExperiment()),
            ("保存 Ctrl+S", () => SaveExperiment()),
            ("另存为", () => SaveExperiment(true)),
            ("导入", () => ImportExperimentProject()),
            ("导出", () => ExportExperimentProject())));
        bar.Children.Add(MenuTool("添加资源", EditorIconPaths.Add,
            ("添加对象", () => Run(() => Pick(false))),
            ("添加模型", () => Run(() => Pick(true))),
            ("添加选中项", () => Run(AddSelected))));
        bar.Children.Add(EditorContainerLayout.ToolbarDivider());
        bar.Children.Add(XylWorkspaceVisuals.Command("撤销", EditorIconPaths.Undo, () => Run(() => Edit(() => _session.History(false)))));
        bar.Children.Add(XylWorkspaceVisuals.Command("重做", EditorIconPaths.Redo, () => Run(() => Edit(() => _session.History(true)))));
        bar.Children.Add(EditorContainerLayout.ToolbarDivider());
        bar.Children.Add(ExperimentTool("运行实验", EditorIconPaths.Play, Start, accent: XylExperimentPalette.Experiment.Accent, toolbar: true));
        bar.Children.Add(ExperimentTool("取消实验", EditorIconPaths.Stop, () => _running?.Cancel(), toolbar: true));
        bar.Children.Add(EditorContainerLayout.ToolbarDivider());
        _tableMode = XylWorkspaceVisuals.ModeButton("表格", () => SwitchNodes(false));
        _nodeMode = XylWorkspaceVisuals.ModeButton("网格", () => SwitchNodes(true));
        bar.Children.Add(_tableMode);
        bar.Children.Add(_nodeMode);
        bar.Children.Add(EditorContainerLayout.ToolbarDivider());
        bar.Children.Add(BuildEditorModes());
        bar.Children.Add(EditorContainerLayout.ToolbarDivider());
        bar.Children.Add(BuildWorkspaceModes());
        TopToolRow.Paint(_tableMode, true);
        return bar;
    }

    private Button MenuTool(string label, string icon, params (string Name, Action Action)[] commands)
    {
        Button button = null!;
        button = ExperimentTool(label, icon, () =>
        {
            var menu = new ContextMenu();
            foreach (var command in commands)
            {
                var item = new MenuItem { Header = command.Name };
                item.Click += (_, _) => command.Action();
                menu.Items.Add(item);
            }
            menu.Open(button);
        }, toolbar: true);
        return button;
    }
}
