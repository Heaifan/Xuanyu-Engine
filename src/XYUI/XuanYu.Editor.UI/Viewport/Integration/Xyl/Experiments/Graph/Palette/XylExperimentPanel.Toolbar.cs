using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private Control BuildTools()
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
        Button addResource = ExperimentTool("添加资源", EditorIconPaths.Add, () =>
        {
            var menu = new ContextMenu();
            void Add(string label, Action action)
            {
                var item = new MenuItem { Header = label };
                item.Click += (_, _) => Run(action);
                menu.Items.Add(item);
            }
            Add("添加对象…", () => Pick(false));
            Add("添加模型…", () => Pick(true));
            menu.Open(addResource);
        }, toolbar: true);
        bar.Children.Add(addResource);
        bar.Children.Add(ExperimentTool("添加选中项", "M2 3 H7 L9 5 H14 V13 H2 Z M8 6 V12 M5 9 H11",
            () => Run(AddSelected), toolbar: true));
        bar.Children.Add(EditorContainerLayout.ToolbarDivider());
        bar.Children.Add(XylWorkspaceVisuals.Command("撤销", EditorIconPaths.Undo, () => Run(() => Edit(() => _session.History(false)))));
        bar.Children.Add(XylWorkspaceVisuals.Command("重做", EditorIconPaths.Redo, () => Run(() => Edit(() => _session.History(true)))));
        bar.Children.Add(EditorContainerLayout.ToolbarDivider());
        bar.Children.Add(ExperimentTool("运行", EditorIconPaths.Play, Start, accent: XylExperimentPalette.Experiment.Accent, toolbar: true));
        bar.Children.Add(ExperimentTool("取消", EditorIconPaths.Stop, () => _running?.Cancel(), toolbar: true));
        bar.Children.Add(EditorContainerLayout.ToolbarDivider());
        _tableMode = XylWorkspaceVisuals.ModeButton("表格", () => SwitchNodes(false));
        _nodeMode = XylWorkspaceVisuals.ModeButton("网格", () => SwitchNodes(true));
        bar.Children.Add(_tableMode);
        bar.Children.Add(_nodeMode);
        TopToolRow.Paint(_tableMode, true);
        return bar;
    }
}
