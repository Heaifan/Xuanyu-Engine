using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly EditorTimelineScroll _sharedTimeScroll = new();
    private readonly Button _sharedTimelineFold = new();
    private Grid _sharedScrollHost = null!;
    private bool _sharedTimelineFolded;
    private GridLength _sharedTimelineHeight, _sharedSplitterHeight;
    private double _sharedTimelineMinimum;

    private void AttachSharedTimelineChrome(Grid body, Panel commands, Panel transport, Panel trailing)
    {
        body.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        _sharedScrollHost = new Grid { ColumnDefinitions = new($"{EditorTimelineChrome.TrackWidth},*") };
        Grid.SetColumn(_sharedTimeScroll, 1); _sharedScrollHost.Children.Add(_sharedTimeScroll);
        Place(body, _sharedScrollHost, 2);
        Place(body, EditorTimelineChrome.Toolbar(commands, transport, trailing, _sharedTimelineFold), 0);
        _sharedTimelineFold.Click += (_, _) => ToggleSharedTimeline();
        _sharedTimeScroll.PositionChanged += _animationTracks.ScrollTime;
        _animationTracks.TimeWindowChanged += RefreshSharedTimelineScroll;
        SetSharedFoldIcon(); RefreshSharedTimelineScroll();
    }

    private void RefreshSharedTimelineScroll()
    {
        _sharedScrollHost.IsVisible = !_curveMode && !_sharedTimelineFolded;
        var (start, span, extent) = _animationTracks.TimeWindow;
        _sharedTimeScroll.Refresh(start, span, extent);
    }

    private void SetSharedFoldIcon() => EditorTimelineChrome.Icon(_sharedTimelineFold,
        _sharedTimelineFolded ? "展开时间轴" : "折叠时间轴", EditorSvgGeometry.Parse(EditorTimelineChrome.FoldGlyph(_sharedTimelineFolded)));

    private void ToggleSharedTimeline()
    {
        if (_sharedTimelineFolded) { ExpandSharedTimeline(); return; }
        var rows = _body.RowDefinitions;
        _sharedTimelineHeight = rows[2].Height;
        _sharedTimelineMinimum = rows[2].MinHeight;
        _sharedSplitterHeight = rows[1].Height;
        _sharedTimelineFolded = true;
        _animationPlot.IsVisible = _timelineSplit.IsVisible = false;
        rows[1].Height = new GridLength(0);
        rows[2].MinHeight = EditorTimelineChrome.ToolbarHeight; rows[2].Height = new GridLength(EditorTimelineChrome.ToolbarHeight);
        SetSharedFoldIcon(); RefreshSharedTimelineScroll();
    }

    private void ExpandSharedTimeline()
    {
        if (!_sharedTimelineFolded) return;
        _sharedTimelineFolded = false;
        var rows = _body.RowDefinitions;
        rows[2].MinHeight = _sharedTimelineMinimum; rows[2].Height = _sharedTimelineHeight;
        rows[1].Height = _sharedSplitterHeight;
        _animationPlot.IsVisible = _timelineSplit.IsVisible = true;
        SetSharedFoldIcon(); RefreshSharedTimelineScroll();
    }
}