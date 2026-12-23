using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private enum WorkspaceMode { Prepare, Split, Results }
    private WorkspaceMode _workspaceMode = WorkspaceMode.Prepare;
    private readonly Button[] _workspaceButtons = new Button[3];
    private Control BuildWorkspaceModes()
    {
        var modes = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3,
            VerticalAlignment = VerticalAlignment.Center };
        string[] names = ["实验准备", "分屏", "结果分析"];
        for (int i = 0; i < names.Length; i++)
        {
            var mode = (WorkspaceMode)i;
            var button = ButtonFor(names[i], () => SetWorkspaceMode(mode));
            button.Padding = new Thickness(7, 2); button.MinWidth = 0;
            _workspaceButtons[i] = button; modes.Children.Add(button);
        }
        return modes;
    }
    private void InitializeWorkspaceLayout()
    {
        _materialSplitter.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            if (e.ClickCount != 2 || !e.GetCurrentPoint(_materialSplitter).Properties.IsLeftButtonPressed) return;
            e.Handled = true;
            if (_showNodes) _graphRatio = .7; else _tableRatio = .4;
            ApplyMaterialLayout();
        }, RoutingStrategies.Tunnel);
        _materialSplitter.PointerReleased += (_, _) => { CaptureMaterialRatio(); AutoSaveExperiment(); };
        WireWorkspaceTitle(_resultPane, WorkspaceMode.Results);
        if (_tableMaterials is Grid table)
            foreach (var pane in table.Children) WireWorkspaceTitle(pane, WorkspaceMode.Prepare);
        ApplyMaterialLayout();
    }
    private void WireWorkspaceTitle(Control pane, WorkspaceMode mode)
    {
        if (pane is not Border { Child: Grid content } ||
            content.Children.FirstOrDefault() is not Border { Child: Grid header }) return;
        var title = header.Children.OfType<TextBlock>().FirstOrDefault();
        if (title is null) return;
        ToolTip.SetTip(title, "双击最大化 / 恢复分屏");
        title.PointerPressed += (_, e) =>
        {
            if (e.ClickCount != 2 || !e.GetCurrentPoint(title).Properties.IsLeftButtonPressed) return;
            e.Handled = true;
            SetWorkspaceMode(_workspaceMode == mode ? WorkspaceMode.Split : mode);
        };
    }
    private void SetWorkspaceMode(WorkspaceMode mode)
    {
        if (mode == WorkspaceMode.Results && (_localModelEditor is not null || _localObjectEditor is not null))
        { _status("请先应用或放弃实验副本。"); return; }
        if (mode == _workspaceMode) return;
        CaptureMaterialRatio();
        _workspaceMode = mode;
        ApplyMaterialLayout(); AutoSaveExperiment();
    }
    private void CaptureMaterialRatio()
    {
        if (_workspaceMode != WorkspaceMode.Split) return;
        double top = RowDefinitions[1].ActualHeight, bottom = RowDefinitions[3].ActualHeight;
        if (top <= 0 || bottom <= 0) return;
        if (_showNodes) _graphRatio = top / (top + bottom); else _tableRatio = top / (top + bottom);
    }
    private void ToggleNodeMaximum() =>
        SetWorkspaceMode(_workspaceMode == WorkspaceMode.Prepare ? WorkspaceMode.Split : WorkspaceMode.Prepare);
    private void RevealWorkspaceMaterials()
    { if (_workspaceMode == WorkspaceMode.Results) SetWorkspaceMode(WorkspaceMode.Prepare); }
    private void ApplyMaterialLayout()
    {
        bool split = _workspaceMode == WorkspaceMode.Split;
        double ratio = _showNodes ? _graphRatio : _tableRatio;
        _settingsPane.IsVisible = true;
        _materialView.IsVisible = _workspaceMode != WorkspaceMode.Results;
        _resultPane.IsVisible = _workspaceMode != WorkspaceMode.Prepare;
        _materialSplitter.IsVisible = split;
        RowDefinitions[0].Height = GridLength.Auto;
        RowDefinitions[1].MinHeight = RowDefinitions[3].MinHeight = split ? 100 : 0;
        RowDefinitions[1].Height = _materialView.IsVisible ? new GridLength(split ? ratio : 1, GridUnitType.Star) : new GridLength(0);
        RowDefinitions[2].Height = new GridLength(split ? 6 : 0);
        RowDefinitions[3].Height = _resultPane.IsVisible ? new GridLength(split ? 1 - ratio : 1, GridUnitType.Star) : new GridLength(0);
        _maximizeNodes.Content = _workspaceMode == WorkspaceMode.Prepare ? "恢复" : "最大化";
        TopToolRow.Paint(_maximizeNodes, _workspaceMode == WorkspaceMode.Prepare);
        for (int i = 0; i < _workspaceButtons.Length; i++) TopToolRow.Paint(_workspaceButtons[i], i == (int)_workspaceMode);
    }
}