using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly Button _snapButton = new();
    private bool _snapAnimation;
    private void BuildToolbar(Panel bar)
    {
        Button Tool(string label, string path, Action action)
        {
            var button = new Button(); ConfigureTopButton(button, label, path);
            button.Click += (_, _) => Run(action); bar.Children.Add(button); return button;
        }
        Tool("新建", "M3 1 H10 L14 5 V15 H3 Z M8 6 V12 M5 9 H11", AddBlankPage);
        Tool("新建组合", "M2 2 H10 V10 H2 Z M6 6 H14 V14 H6 Z",
            ()=>CreateSymbolPage(XuanYu.Editor.Xyv.SymbolDocumentKind.Composite, XuanYu.Editor.Xyv.VectorAssetLibrary.Composites));
        var open = new Button(); ConfigureTopButton(open, "打开 SVG", "M1 4 H6 L8 6 H15 L12 14 H1 Z M1 4 V2 H7 L9 4 H14 V6");
        open.Click += async (_, _) => await OpenAsync(); bar.Children.Add(open);
        ConfigureTopButton(_exportAsset, "导出资产 / 另存为", "M2 6 V14 H14 V6 M8 1 V11 M4 5 L8 1 12 5");
        _exportAsset.Click += (_, _) => Run(ShowExport); bar.Children.Add(_exportAsset);
        Tool("保存资产", "M2 2 H12 L14 4 V14 H2 Z M5 2 V6 H11 V2 M5 14 V9 H11 V14", SaveManagedAsset);
        ConfigureTopButton(_undo, "撤销", "M6 2 L1 7 6 12 M1 7 H10 Q15 7 15 13");
        ConfigureTopButton(_redo, "重做", "M10 2 L15 7 10 12 M15 7 H6 Q1 7 1 13");
        _undo.Click += (_, _) => RunHistory(false); _redo.Click += (_, _) => RunHistory(true);
        bar.Children.Add(_undo); bar.Children.Add(_redo);
        var grid = new Button(); ConfigureTopButton(grid, "网格", "M2 2 H14 V14 H2 Z M6 2 V14 M10 2 V14 M2 6 H14 M2 10 H14");
        grid.Click += (_, _) => { _canvas.ToggleGrid(); TopToolRow.Paint(grid, _canvas.ShowGrid); };
        bar.Children.Add(grid); TopToolRow.Paint(grid, _canvas.ShowGrid);
        ConfigureTopButton(_snapButton, "吸附", "M2 2 V10 Q2 15 8 15 Q14 15 14 10 V2 H10 V10 Q10 11 8 11 Q6 11 6 10 V2 Z M2 5 H6 M10 5 H14");
        _snapButton.Click += (_, _) =>
        {
            if (_animationMode) _snapAnimation = !_snapAnimation; else _canvas.SnapEnabled = !_canvas.SnapEnabled;
            RefreshTopSnap();
        };
        bar.Children.Add(_snapButton);
        Tool("编组", "M2 2 H10 V10 H2 Z M6 6 H14 V14 H6 Z", GroupSelected);
    }
    private void RefreshTopSnap()
    {
        _animationTracks.SnapSeconds = _curveView.SnapSeconds = _snapAnimation;
        TopToolRow.Paint(_snapButton, _animationMode ? _snapAnimation : _canvas.SnapEnabled);
        ToolTip.SetTip(_snapButton, _animationMode ? "时间刻度与关键帧吸附（Shift 临时吸附）" : "吸附可见网格；10 DIP 内优先真实顶点。蓝色：网格；绿色：顶点。");
    }
    private static void ConfigureTopButton(Button button, string label, string path)
    {
        StyleButton(button);
        var icon = new Path { Data = StreamGeometry.Parse(path), Width = 14, Height = 14, Stretch = Stretch.Uniform,
            Stroke = EditorTheme.TextSub, StrokeThickness = 1.3, Fill = Brushes.Transparent, VerticalAlignment = VerticalAlignment.Center };
        var text = new TextBlock { Text = label, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
        button.Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Children = { icon, text } };
        ToolTip.SetTip(button, label); Avalonia.Automation.AutomationProperties.SetName(button, label);
    }
}