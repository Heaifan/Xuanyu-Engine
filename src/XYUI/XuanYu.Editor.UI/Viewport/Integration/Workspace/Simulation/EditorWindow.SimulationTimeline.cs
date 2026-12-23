using Avalonia.Controls;
using XuanYu.Editor.Pages;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    private Grid _timelineHost = null!;
    private GridSplitter _timelineSplit = null!, _timelineLeftSplit = null!, _timelineLogSplit = null!;
    private LogPanel _timelineLog = null!;
    private SimulationTimelinePanel _timelinePanel = null!;
    private readonly RowDefinition _timelineSpace = new() { Height = new GridLength(0) };
    private readonly RowDefinition _timelineRow = new() { Height = new GridLength(0) };
    private double _timelineHeight = 196;
    private bool _timelineShown;

    private void AttachSimulationTimeline(Grid workspace, LogPanel log, GridSplitter logSplit, GridSplitter leftSplit)
    {
        _timelineHost = workspace; _timelineLog = log; _timelineLogSplit = logSplit; _timelineLeftSplit = leftSplit;
        _timelinePanel = new SimulationTimelinePanel(_wb, _topBar.Simulation);
        _timelineSplit = MakeSplitter(GridResizeDirection.Rows);
        Grid.SetRow(_timelineSplit, 1); Grid.SetColumnSpan(_timelineSplit, 5);
        Grid.SetRow(_timelinePanel, 2); Grid.SetColumnSpan(_timelinePanel, 5);
        workspace.Children.Add(_timelineSplit); workspace.Children.Add(_timelinePanel);
        _timelinePanel.FoldChanged += ApplyTimelineLayout;
        _topBar.Simulation.FrameAdvanced += () => { if (_timelineShown) _timelinePanel.RefreshTime(); };
        ApplyTimelineLayout();
    }

    private void RefreshSimulationTimeline()
    {
        bool shown = _wb.CurrentId == PageId.Simulation && !IsSimulationLabView && !IsWorkflowView;
        if (shown != _timelineShown)
        {
            RememberTimelineHeight();
            _timelineShown = shown;
            UpdateTimelineRows();
            ApplyTimelineLayout();
        }
        _timelinePanel.Refresh();
    }

    private void RememberTimelineHeight()
    {
        var row = _timelineRow;
        if (_timelineShown && row.MinHeight > EditorTimelineChrome.ToolbarHeight && row.ActualHeight >= row.MinHeight)
            _timelineHeight = row.ActualHeight;
    }

    private void ApplyTimelineLayout()
    {
        RememberTimelineHeight();
        bool expanded = _timelineShown && !_timelinePanel.IsFolded;
        double height = expanded ? _timelineHeight : _timelineShown ? EditorTimelineChrome.ToolbarHeight : 0;
        _timelineSpace.Height = new GridLength(expanded ? EditorContainerStyles.SplitterSize : 0);
        _timelineRow.MinHeight = expanded ? 124 : height;
        _timelineRow.Height = new GridLength(height);
        _timelineSplit.IsVisible = expanded;
        _timelinePanel.IsVisible = _timelineShown;
    }

    private void UpdateTimelineRows()
    {
        var rows = _timelineHost.RowDefinitions;
        if (_timelineShown)
        {
            rows.Insert(1, _timelineSpace); rows.Insert(2, _timelineRow);
        }
        else
        {
            rows.Remove(_timelineRow); rows.Remove(_timelineSpace);
        }
        Grid.SetRow(_timelineLogSplit, _timelineShown ? 3 : 1);
        Grid.SetRow(_timelineLog, _timelineShown ? 4 : 2);
        Grid.SetRowSpan(_leftPanel, _timelineShown ? 1 : 3);
        Grid.SetRowSpan(_timelineLeftSplit, _timelineShown ? 1 : 3);
        Grid.SetColumn(_timelineLog, _timelineShown ? 0 : 2);
        Grid.SetColumnSpan(_timelineLog, _timelineShown ? 5 : 3);
        Grid.SetColumn(_timelineLogSplit, _timelineShown ? 0 : 2);
        Grid.SetColumnSpan(_timelineLogSplit, _timelineShown ? 5 : 3);
    }
}