using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private Control _settingsPane = null!, _resultPane = null!;
    private GridSplitter _materialSplitter = null!, _sourceSplitter = null!;
    private readonly ContentControl _sourceHost = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
    private Button _editorModeButton = null!;
    private double _tableRatio = .4, _graphRatio = .7;

    private void BuildFixedLayout()
    {
        Margin = new Thickness(EditorSpacing.Sm); ClipToBounds = true;
        RowDefinitions = new("Auto,2*,6,3*");
        ColumnDefinitions = new("*,0,0");
        var materials = new Grid { ColumnDefinitions = new("2*,6,3*"), ColumnSpacing = 0, ClipToBounds = true };
        Place(materials, Pane("对象材料 · 实验副本", "Types/xyl-object", ScrollBody(_objects, true), XylExperimentPalette.Object,
            ExperimentTool("添加对象", EditorIconPaths.Add, () => Run(() => Pick(false)), accent: XylExperimentPalette.Object.Accent)), 0, 0);
        Place(materials, Pane("模型材料 · 输入绑定", "Types/code", ScrollBody(_models), XylExperimentPalette.Model,
            ExperimentTool("添加模型", EditorIconPaths.Add, () => Run(() => Pick(true)), accent: XylExperimentPalette.Model.Accent)), 0, 2);
        Place(materials, new GridSplitter { ResizeDirection = GridResizeDirection.Columns, ResizeBehavior = GridResizeBehavior.PreviousAndNext, Background = EditorTheme.Border, HorizontalAlignment = HorizontalAlignment.Stretch }, 0, 1);
        _tableMaterials = materials; _nodeView = BuildNodes(); _materialView.Content = materials;
        _settingsPane = new StackPanel { Children = { BuildSettings() } };
        SetColumnSpan(_settingsPane, 3);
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
        _sourceSplitter = new GridSplitter { ResizeDirection = GridResizeDirection.Columns,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext, Background = EditorTheme.Border,
            HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch };
        SetRowSpan(_sourceSplitter, 3); Place(this, _sourceSplitter, 1, 1);
        SetRowSpan(_sourceHost, 3); Place(this, _sourceHost, 1, 2);
        _sourceHost.Content = BuildSourceEditor();
        InitializeWorkspaceLayout(); SetEditorMode(0);
    }

    private Control BuildEditorModes()
    {
        string[] names = ["GUI", "双栏", "源码"];
        _editorModeButton = new Button();
        ConfigureEditorModeButton(0);
        var menu = EditorMenuStyles.Create(Enumerable.Range(0, names.Length)
            .Select(mode => (Header: names[mode], Action: (Action)(() => SetEditorMode(mode)))));
        _editorModeButton.Click += (_, _) => menu.Open(_editorModeButton);
        return _editorModeButton;
    }

    private void ConfigureEditorModeButton(int mode)
    {
        string[] names = ["GUI", "双栏", "源码"];
        string[] icons = [EditorIconPaths.GuiView, EditorIconPaths.SplitView, EditorIconPaths.SourceView];
        EditorToolStyles.Configure(_editorModeButton, "编辑模式", icons[mode], names[mode], toolbar: true);
        var command = (Control)_editorModeButton.Content!;
        _editorModeButton.Content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = EditorSpacing.Xs,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { command, EditorSelectionGlyphs.CreateDropDownIcon() }
        };
    }

    private void SetEditorMode(int mode)
    {
        if (_sourceInvalid && mode != 2)
        {
            _status("请先修复源码 JSON 草稿，再切换编辑模式。");
            return;
        }
        ColumnDefinitions[0].Width = mode == 2 ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        ColumnDefinitions[1].Width = new GridLength(mode == 1 ? 6 : 0);
        ColumnDefinitions[2].Width = mode == 0 ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        _sourceHost.IsVisible = mode != 0; _sourceSplitter.IsVisible = mode == 1;
        ConfigureEditorModeButton(mode);
        TopToolRow.Paint(_editorModeButton, true);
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