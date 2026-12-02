using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly XyvCurveView _curveView = new();
    private readonly TextBox _channelSearch = new() { Width = 124, PlaceholderText = "编号 / 对象 / 属性" };
    private readonly Grid _animationPlot = new() { ColumnDefinitions = new("*,0,0") };
    private readonly GridSplitter _curveSplit = Split(GridResizeDirection.Columns);
    private GridLength _curveNameWidth = new(180);
    private readonly Button _timelineTab = new() { Content = "关键帧" }, _curveTab = new() { Content = "曲线" };
    private Control _timelineScroll = null!;
    private bool _curveMode;
    private int[] _curveSources = [];
    private readonly Dictionary<int, IReadOnlyList<XyvCurveSeries>> _curveCache = [];
    private readonly Button _soloChannel = new();

    private Control BuildAnimationWorkspace(Grid body, Control scroll, Panel controls)
    {
        ConfigureCurveOptions(); _timelineScroll = scroll;
        Place(_animationPlot, scroll, 0); Place(_animationPlot, _curveSplit, 0, 1); Place(_animationPlot, _curveView, 0, 2);
        Place(body, _animationPlot, 1);
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, Background = EditorTheme.PanelHeaderBg };
        foreach (var tab in new[] { _timelineTab, _curveTab }) { StyleButton(tab); bar.Children.Add(tab); }
        ToolTip.SetTip(_timelineTab, "关键帧时间轴"); ToolTip.SetTip(_curveTab, "曲线编辑器");
        _timelineTab.Click += (_, _) => Run(() => SetCurveMode(false));
        _curveTab.Click += (_, _) => Run(() => SetCurveMode(true));
        bar.Children.Add(_channelSearch);
        SetTransportIcon(_focusAnimation, "M1 5 V1 H5 M11 1 H15 V5 M15 11 V15 H11 M5 15 H1 V11 M5 5 H11 V11 H5 Z", "聚焦动画目标");
        bar.Children.Add(_focusAnimation);
        SetTransportIcon(_soloChannel, "M2 2 H14 V14 H2 Z M5 5 H11 V11 H5 Z", "隔离选中的通道 / 恢复（小键盘 /）");
        _soloChannel.Click += (_, _) => Run(_animationTracks.ToggleChannelSolo); bar.Children.Add(_soloChannel);
        bar.Children.Add(KeyTool("M1 8 Q8 0 15 8 Q8 16 1 8 Z M6 8 L8 6 10 8 8 10 Z", "显示选中通道", () => _animationTracks.SetSelectedVisible(true)));
        bar.Children.Add(KeyTool("M1 8 Q8 0 15 8 Q8 16 1 8 Z M2 2 L14 14", "隐藏选中通道", () => _animationTracks.SetSelectedVisible(false)));
        bar.Children.Add(controls); bar.Children.Add(_curveMaxButton);
        ConfigureCurveMaxButton();
        Place(body, new ScrollViewer { Content = bar, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled }, 0);
        _channelSearch.TextChanged += (_, _) => { _animationTracks.SetSearch(_channelSearch.Text ?? ""); ScrollToChannel(); };
        _curveView.Seek += t => { PauseAnimation(); SeekAnimation(t); };
        _curveView.KeySelected += (source, time, multi) => Run(() => _animationTracks.PickCurveKey(source, time, multi));
        _curveView.KeyLimits = (source, component, key) => SourceDirty ? null : _playback?.GetCurveKeyLimits(source, component, key);
        _curveView.PreviewKey = (source, component, key, limits, target) => _playback!.PreviewCurveKey(source, component, key, limits, target);
        _curveView.KeyEdited += (source, component, key, target) => Run(() => CommitKeyEdit(source, [target.Seconds],
            () => _document.EditAnimationCurveKey(source, component, key, target.Seconds, target.Value)));
        _curveView.KeyDown += (_, e) => { if (!e.Handled) OnTimelineKey(e); };
        SetCurveMode(false); return Frame(body);
    }
    private void ZoomAnimationWorkspace(double factor)
    {
        if (_curveMode) _curveView.ZoomCentered(1 / factor); else _animationTracks.ZoomTime(factor);
    }
    private void FitAnimationWorkspace()
    {
        if (_curveMode) _curveView.Fit(); else _animationTracks.FitTime();
    }
    private void SetCurveMode(bool curve)
    {
        if (_curveMode == curve && _animationMode) return;
        if (_animationMode) RememberAnimationLayout();
        if (_curveMode && !curve) _curveNameWidth = _animationPlot.ColumnDefinitions[0].Width;
        _curveMode = curve; _animationTracks.SetNamesOnly(curve);
        var columns = _animationPlot.ColumnDefinitions;
        columns[0].MinWidth = curve ? 100 : 0; columns[2].MinWidth = curve ? 120 : 0;
        columns[0].Width = curve ? _curveNameWidth : new GridLength(1, GridUnitType.Star);
        columns[1].Width = new GridLength(curve ? 6 : 0);
        columns[2].Width = curve ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        _curveView.IsVisible = _curveSplit.IsVisible = _curveMaxButton.IsVisible = curve;
        TopToolRow.Paint(_timelineTab, !curve); TopToolRow.Paint(_curveTab, curve);
        if (_animationMode) RestoreAnimationLayout();
        if (!curve) { ScrollToChannel(); return; }
        SyncCurveSelection(_animationTracks.SelectedChannel?.SourceIndex ?? -1); _curveView.Focus();
    }
    private void BindCurveChannels(XyvPlayback? playback)
    {
        _curveCache.Clear(); _curveSources = [];
        _curveView.Bind([], playback?.Duration ?? 0);
    }
    private void SyncCurveSelection(int source)
    {
        if (!_curveMode || _playback is not { } playback) return;
        var sources = _animationTracks.SelectedSources.Where(_animationTracks.SourceVisible).Order().ToArray();
        if (!_curveSources.SequenceEqual(sources))
        {
            _curveSources = sources;
            foreach (int i in sources)
                if (!_curveCache.ContainsKey(i)) _curveCache[i] = playback.GetCurves(i);
            _curveView.Bind(sources.SelectMany(i => _curveCache[i].Select((curve, component) =>
                new XyvDisplayedCurve(i, component, curve))).ToArray(), playback.Duration);
        }
        _curveView.SetSelected(_animationTracks.Selection.SelectMany(pair => pair.Value.Select(k =>
            (pair.Key, playback.Channels.First(c => c.SourceIndex == pair.Key).KeySeconds[k]))));
        _curveView.SetPosition(_animationPosition);
    }
}