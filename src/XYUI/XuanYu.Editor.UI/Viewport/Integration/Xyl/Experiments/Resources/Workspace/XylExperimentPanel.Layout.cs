using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private Control _settingsPane = null!, _resultPane = null!;
    private GridSplitter _materialSplitter = null!;
    private double _tableRatio = .4, _graphRatio = .7;

    private void BuildFixedLayout()
    {
        Margin = new Thickness(EditorSpacing.Sm); ClipToBounds = true;
        RowDefinitions = new("Auto,2*,6,3*");
        var materials = new Grid { ColumnDefinitions = new("2*,6,3*"), ColumnSpacing = 0, ClipToBounds = true };
        Place(materials, Pane("对象材料 · 实验副本", "Types/xyl-object", ScrollBody(_objects, true), XylExperimentPalette.Object,
            ExperimentTool("添加对象", EditorIconPaths.Add, () => Run(() => Pick(false)), accent: XylExperimentPalette.Object.Accent)), 0, 0);
        Place(materials, Pane("模型材料 · 输入绑定", "Types/code", ScrollBody(_models), XylExperimentPalette.Model,
            ExperimentTool("添加模型", EditorIconPaths.Add, () => Run(() => Pick(true)), accent: XylExperimentPalette.Model.Accent)), 0, 2);
        Place(materials, new GridSplitter { ResizeDirection = GridResizeDirection.Columns, ResizeBehavior = GridResizeBehavior.PreviousAndNext, Background = EditorTheme.Border, HorizontalAlignment = HorizontalAlignment.Stretch }, 0, 1);
        _tableMaterials = materials; _nodeView = BuildNodes(); _materialView.Content = materials;
        _settingsPane = BuildSettings();
        Place(this, _settingsPane, 0, 0); Place(this, _materialView, 1, 0);
        _materialSplitter = new GridSplitter { ResizeDirection = GridResizeDirection.Rows,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext, ShowsPreview = true,
            Background = EditorTheme.Border, HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch };
        Place(this, _materialSplitter, 2, 0);
        var results = new Grid { RowDefinitions = new("Auto,*"), ClipToBounds = true };
        Place(results, _resultTools, 0, 0); Place(results, BuildAnalysisBody(), 1, 0);
        _resultPane = Pane("实验结果与分析", "Types/data", results, XylExperimentPalette.Experiment);
        Place(this, _resultPane, 3, 0);
        InitializeWorkspaceLayout();
    }

    private static ScrollViewer ScrollBody(Control body, bool horizontal = false) => new()
    {
        Content = body, HorizontalScrollBarVisibility = horizontal ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch
    };

    private static Control Pane(string title, string icon, Control body,
        (IBrush Accent, IBrush Header, IBrush Border) colors, Control? action = null) =>
        XylWorkspaceVisuals.Pane(title, icon, body, colors, action);
}