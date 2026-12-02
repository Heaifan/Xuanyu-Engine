using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    private readonly XyvPanel _xyv = new() { IsVisible = false, Focusable = true };
    internal XyvPanel VectorEditor => _xyv;
    private Control[] _normalToolsLayout = [];
    private LogPanel _workspaceLog = null!;
    private GridSplitter _workspaceLogSplit = null!;
    private bool _normalLogFold, _toolsLogFold = true;

    private void AttachTools(Grid workspace, LogPanel bottom, GridSplitter bottomSplit,
        Control viewport, GridSplitter leftSplit, GridSplitter rightSplit)
    {
        _normalToolsLayout = [_leftPanel, viewport, _rightHost, leftSplit, rightSplit];
        _workspaceLog = bottom; _workspaceLogSplit = bottomSplit;
        _xyv.AssetInUse = id => _wb.Scene.UsesManagedAsset(id);
        Grid.SetColumnSpan(_xyv, 5); workspace.Children.Add(_xyv);
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (_xyv.IsVisible) _xyv.HandleWorkspaceShortcut(e);
        }, RoutingStrategies.Tunnel);
    }

    private void SetToolsLayout(bool tools)
    {
        if (_xyv.IsVisible == tools) return;
        if (tools) _normalLogFold = _workspaceLog.IsFolded;
        else _toolsLogFold = _workspaceLog.IsFolded;
        foreach (var control in _normalToolsLayout) control.IsVisible = !tools;
        _xyv.IsVisible = tools;
        foreach (var control in new Control[] { _workspaceLog, _workspaceLogSplit })
        {
            Grid.SetColumn(control, tools ? 0 : 2);
            Grid.SetColumnSpan(control, tools ? 5 : 3);
        }
        _workspaceLog.SetFolded(tools ? _toolsLogFold : _normalLogFold);
    }
}