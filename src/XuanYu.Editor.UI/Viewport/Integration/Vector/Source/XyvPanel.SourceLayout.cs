using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Styling;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private bool _sourceOpen;
    private readonly Button _sourceToggle = new() { Content = "SVG 源码" };
    private readonly StackPanel _viewCommands = new() { Orientation = Orientation.Horizontal, Spacing = 2 };
    private readonly Grid _sourceWorkspace = new() { ColumnDefinitions = new("*,0,0") };
    private readonly Grid _canvasArea = new() { ColumnDefinitions = new("52,*") };
    private readonly GridSplitter _sourceSplit = Split(GridResizeDirection.Columns);
    private Control _sourceArea = null!;

    private Control BuildCanvas()
    {
        var layout = new Grid { RowDefinitions = new("26,*,30") };
        Place(layout, BuildCanvasHeader(), 0);
        Place(_canvasArea, new Border { Background = EditorTheme.PanelHeaderBg,
            Padding = new Thickness(2, 4), Child = new ScrollViewer { Content = _drawing, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled } }, 0);
        Place(_canvasArea, _canvas, 0, 1);
        _sourceArea = BuildSourceModes(BuildSourceArea());
        Place(_sourceWorkspace, _canvasArea, 0);
        Place(_sourceWorkspace, _sourceSplit, 0, 1);
        Place(_sourceWorkspace, _sourceArea, 0, 2);
        Place(layout, _sourceWorkspace, 1);
        Place(layout, BuildPageTabs(), 2);
        return Frame(layout);
    }

    private Control BuildCanvasHeader()
    {
        var row = new Grid { ColumnDefinitions = new("Auto,*,Auto") };
        Place(row, WorkspacePanelHeader.CreateLabel("SVG 文档 · 画布"), 0);
        row.Children[0].Margin = new Thickness(8, 0, 4, 0);
        StyleButton(_sourceToggle); _sourceToggle.Height = 24;
        _sourceToggle.HorizontalAlignment = HorizontalAlignment.Left;
        _sourceToggle.Click += (_, _) => { _sourceOpen = !_sourceOpen; UpdateSourceView(); if(_sourceOpen && _editingSource) _source.Focus(); };
        ToolTip.SetTip(_sourceToggle, "展开或收起源码栏");
        Place(row, _sourceToggle, 0, 1);
        Add(_viewCommands, "尺寸", OpenCanvasSize);
        Add(_viewCommands, "适合画布", () => { if (_animationMode) _canvas.FitAnimationPage(); else _canvas.FitAll(); });
        StyleButton(_zoom); _zoom.Click += (_, _) => _canvas.ResetZoom();
        _zoom.MinWidth = 64;
        ToolTip.SetTip(_zoom, "当前缩放 · 单击恢复 100%"); _viewCommands.Children.Add(_zoom);
        foreach (var button in _viewCommands.Children.OfType<Button>()) button.Height = 24;
        Place(row, _viewCommands, 0, 2);
        return new Border { Child = row, Background = EditorTheme.PanelHeaderBg,
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0, 0, 0, 1) };
    }

    private Control BuildSourceArea()
    {
        var body = new Grid { RowDefinitions = new("Auto,*,Auto") };
        var commands = new WrapPanel { Background = EditorTheme.PanelHeaderBg };
        StyleButton(_applySource); StyleButton(_discardSource);
        _applySource.Click += (_, _) => ApplySource();
        _discardSource.Click += (_, _) => DiscardSource();
        StyleButton(_sourceEditToggle); _sourceEditToggle.Click += (_, _) => Run(ToggleSourceEdit);
        commands.Children.Add(_sourceEditToggle); commands.Children.Add(_applySource); commands.Children.Add(_discardSource);
        var copy = new Button { Content = "复制" }; StyleButton(copy);
        copy.Click += async (_, _) => await CopySourceAsync(); commands.Children.Add(copy);
        ScrollViewer.SetHorizontalScrollBarVisibility(_source, ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(_source, ScrollBarVisibility.Auto);
        body.Styles.Add(new Style(x => x.OfType<TextBox>().Template().OfType<Border>().Name("PART_BorderElement"))
        { Setters = { new Setter(Border.BorderBrushProperty, EditorTheme.Border),
            new Setter(Border.BorderThicknessProperty, new Thickness(1)) } });
        body.Styles.Add(new Style(x => x.OfType<TextBox>().Class(":focus").Template().OfType<Border>().Name("PART_BorderElement"))
        { Setters = { new Setter(Border.BorderBrushProperty, EditorTheme.Accent),
            new Setter(Border.BorderThicknessProperty, new Thickness(1)) } });
        Place(body, commands, 0); Place(body, _sourceHost, 1);
        _sourceHost.Content = _source;
        var footer = new StackPanel { Background = EditorTheme.PanelHeaderBg, Children = { _sourceFeedback, _sourcePosition } };
        Place(body, footer, 2);
        return Frame(body);
    }

    private void UpdateSourceView()
    {
        bool show = _sourceOpen;
        _sourceToggle.IsVisible = true;
        if (_sourceArea.IsVisible != show)
        {
            _sourceWorkspace.ColumnDefinitions[0].MinWidth = show ? 180 : 0;
            _sourceWorkspace.ColumnDefinitions[2].MinWidth = show ? 130 : 0;
            _sourceWorkspace.ColumnDefinitions[0].Width = new GridLength(show ? 2 : 1, GridUnitType.Star);
            _sourceWorkspace.ColumnDefinitions[1].Width = new GridLength(show ? 6 : 0);
            _sourceWorkspace.ColumnDefinitions[2].Width = show ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        }
        _sourceArea.IsVisible = _sourceSplit.IsVisible = show;
        TopToolRow.Paint(_sourceToggle, show);
        if (show) { RefreshSourceBrowser(); NavigateSource(_layers.SelectedIndex); }
    }
}