using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly XyvCurveView _curveView = new();
    private readonly TextBox _channelSearch = new() { Width = 190, PlaceholderText = "编号 / 对象 / 属性" };
    private readonly Grid _animationPlot = new() { ColumnDefinitions = new("*,0") };
    private readonly Button _timelineTab = new() { Content = "关键帧时间轴" }, _curveTab = new() { Content = "曲线编辑器" };
    private readonly StackPanel _curveTools = new() { Orientation = Orientation.Horizontal, Spacing = 4, IsVisible = false };
    private Control _timelineScroll = null!;
    private bool _curveMode;
    private int[] _curveSources = [];
    private readonly Dictionary<int, IReadOnlyList<XyvCurveSeries>> _curveCache = [];
    private readonly Button _soloChannel = new() { Content = "隔离通道" };

    private Control BuildAnimationWorkspace(Grid body, Control scroll)
    {
        ConfigureCurveOptions(); _timelineScroll = scroll;
        Place(_animationPlot, scroll, 0); Place(_animationPlot, _curveView, 0, 1);
        Place(body, _animationPlot, 1);
        var root = new Grid { RowDefinitions = new("30,*") };
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Background = EditorTheme.PanelHeaderBg };
        foreach (var tab in new[] { _timelineTab, _curveTab }) { StyleButton(tab); bar.Children.Add(tab); }
        _timelineTab.Click += (_, _) => Run(() => SetCurveMode(false));
        _curveTab.Click += (_, _) => Run(() => SetCurveMode(true));
        bar.Children.Add(_channelSearch);
        _curveTools.Children.Add(KeyTool("M2 2 H6 V4 H4 V6 H2 Z M10 2 H14 V6 H12 V4 H10 Z M2 10 H4 V12 H6 V14 H2 Z M12 10 H14 V14 H10 V12 H12 Z", "适应曲线视图 (Home)", _curveView.Fit));
        ToolTip.SetTip(_curveTools, "首周期 · 单帧 Ctrl 仅时间 / Alt 仅数值 · Shift 多选后拖动已选帧统一移动时间 · 重合控制柄按 Alt 点击 · Esc 取消");
        bar.Children.Add(_focusAnimation);
        StyleButton(_soloChannel); ToolTip.SetTip(_soloChannel, "隔离选中的通道 / 恢复（小键盘 /）");
        _soloChannel.Click += (_, _) => Run(_animationTracks.ToggleChannelSolo); bar.Children.Add(_soloChannel);
        bar.Children.Add(KeyTool("M1 8 Q8 0 15 8 Q8 16 1 8 Z M6 8 L8 6 10 8 8 10 Z", "显示选中通道", () => _animationTracks.SetSelectedVisible(true)));
        bar.Children.Add(KeyTool("M1 8 Q8 0 15 8 Q8 16 1 8 Z M2 2 L14 14", "隐藏选中通道", () => _animationTracks.SetSelectedVisible(false)));
        bar.Children.Add(_curveTools);
        Place(root, bar, 0); Place(root, body, 1);
        _channelSearch.TextChanged += (_, _) => { _animationTracks.SetSearch(_channelSearch.Text ?? ""); ScrollToChannel(); };
        _curveView.Seek += t => { PauseAnimation(); SeekAnimation(t); };
        _curveView.KeySelected += (source, time, multi) => Run(() => _animationTracks.PickCurveKey(source, time, multi));
        _curveView.KeyLimits = (source, component, key) => SourceDirty ? null : _playback?.GetCurveKeyLimits(source, component, key);
        _curveView.PreviewKey = (source, component, key, limits, target) => _playback!.PreviewCurveKey(source, component, key, limits, target);
        _curveView.KeyEdited += (source, component, key, target) => Run(() => CommitKeyEdit(source, [target.Seconds],
            () => _document.EditAnimationCurveKey(source, component, key, target.Seconds, target.Value)));
        _curveView.KeyDown += (_, e) => { if (!e.Handled) OnTimelineKey(e); };
        SetCurveMode(false);
        return Frame(root);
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
        _curveMode = curve; _animationTracks.SetNamesOnly(curve);
        _animationPlot.ColumnDefinitions[0].Width = curve ? new GridLength(_animationTracks.NameWidth + 16) : new GridLength(1, GridUnitType.Star);
        _animationPlot.ColumnDefinitions[1].Width = curve ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        _curveView.IsVisible = _curveTools.IsVisible = curve;
        TopToolRow.Paint(_timelineTab, !curve); TopToolRow.Paint(_curveTab, curve);
        if (!curve) { ScrollToChannel(); return; }
        SyncCurveSelection(_animationTracks.SelectedChannel?.SourceIndex ?? -1);
        _curveView.Focus();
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