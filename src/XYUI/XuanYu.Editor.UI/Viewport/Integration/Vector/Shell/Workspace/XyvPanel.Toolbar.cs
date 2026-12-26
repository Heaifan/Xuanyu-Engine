using Avalonia.Controls;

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
        Tool("新建", EditorIconPaths.NewFile, AddBlankPage);
        Tool("新建元素", "M2 2H14V14H2Z M8 5V11 M5 8H11",
            () => CreateSymbolPage(XuanYu.Editor.Xyv.SymbolDocumentKind.Primitive, XuanYu.Editor.Xyv.VectorAssetLibrary.Elements));
        Tool("新建组合", EditorIconPaths.Group,
            ()=>CreateSymbolPage(XuanYu.Editor.Xyv.SymbolDocumentKind.Composite, XuanYu.Editor.Xyv.VectorAssetLibrary.Composites));
        var open = new Button(); ConfigureTopButton(open, "打开 SVG", EditorIconPaths.Open);
        open.Click += async (_, _) => await OpenAsync(); bar.Children.Add(open);
        ConfigureTopButton(_exportAsset, "导出资产 / 另存为", "M2 6 V14 H14 V6 M8 1 V11 M4 5 L8 1 12 5");
        _exportAsset.Click += (_, _) => Run(ShowExport); bar.Children.Add(_exportAsset);
        Tool("保存资产", EditorIconPaths.Save, SaveManagedAsset);
        ConfigureTopButton(_undo, "撤销", EditorIconPaths.Undo);
        ConfigureTopButton(_redo, "重做", EditorIconPaths.Redo);
        _undo.Click += (_, _) => RunHistory(false); _redo.Click += (_, _) => RunHistory(true);
        bar.Children.Add(_undo); bar.Children.Add(_redo);
        var grid = new Button(); ConfigureTopButton(grid, "网格", EditorIconPaths.Grid);
        grid.Click += (_, _) => { _canvas.ToggleGrid(); TopToolRow.Paint(grid, _canvas.ShowGrid); };
        bar.Children.Add(grid); TopToolRow.Paint(grid, _canvas.ShowGrid);
        ConfigureTopButton(_snapButton, "吸附", EditorIconPaths.Snap);
        _snapButton.Click += (_, _) =>
        {
            if (_animationMode) _snapAnimation = !_snapAnimation; else _canvas.SnapEnabled = !_canvas.SnapEnabled;
            RefreshTopSnap();
        };
        bar.Children.Add(_snapButton);
        Tool("编组", EditorIconPaths.Group, GroupSelected);
    }
    private void RefreshTopSnap()
    {
        _animationTracks.SnapSeconds = _curveView.SnapSeconds = _snapAnimation;
        TopToolRow.Paint(_snapButton, _animationMode ? _snapAnimation : _canvas.SnapEnabled);
        ToolTip.SetTip(_snapButton, _animationMode ? "时间刻度与关键帧吸附（Shift 临时吸附）" : "吸附可见网格；10 DIP 内优先真实顶点。蓝色：网格；绿色：顶点。");
    }
    private static void ConfigureTopButton(Button button, string label, string path)
    {
        TopToolRow.ConfigureCompactTool(button, label, path, toolbar: true);
    }
}