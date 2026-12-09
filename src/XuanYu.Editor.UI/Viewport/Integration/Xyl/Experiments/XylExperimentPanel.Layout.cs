using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private void BuildFixedLayout()
    {
        Margin = new Thickness(8); ClipToBounds = true;
        RowDefinitions = new("Auto,2*,6,3*");
        RowDefinitions[1].MinHeight = 100; RowDefinitions[3].MinHeight = 100;
        var materials = new Grid { ColumnDefinitions = new("*,*"), ColumnSpacing = 8, ClipToBounds = true };
        Place(materials, Pane("对象材料", "Types/xyl-object", ScrollBody(_objects, true), XylExperimentPalette.Object,
            ExperimentTool("添加对象", "M8 2 V14 M2 8 H14", () => Run(() => Pick(false)), accent: XylExperimentPalette.Object.Accent)), 0, 0);
        Place(materials, Pane("模型材料", "Types/code", ScrollBody(_models), XylExperimentPalette.Model,
            ExperimentTool("添加模型", "M8 2 V14 M2 8 H14", () => Run(() => Pick(true)), accent: XylExperimentPalette.Model.Accent)), 0, 1);
        _tableMaterials = materials; _nodeView = BuildNodes(); _materialView.Content = materials;
        Place(this, BuildSettings(), 0, 0); Place(this, _materialView, 1, 0);
        Place(this, new GridSplitter { ResizeDirection = GridResizeDirection.Rows,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext, ShowsPreview = true,
            Background = EditorTheme.Border, HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch }, 2, 0);
        var results = new Grid { RowDefinitions = new("Auto,*"), ClipToBounds = true };
        Place(results, _resultTools, 0, 0); Place(results, ScrollBody(_results, true), 1, 0);
        Place(this, Pane("实验结果与分析", "Types/data", results, XylExperimentPalette.Experiment), 3, 0);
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