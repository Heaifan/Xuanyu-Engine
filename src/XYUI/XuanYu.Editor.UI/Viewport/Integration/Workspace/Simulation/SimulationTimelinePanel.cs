using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Timeline;
using XuanYu.Editor.UI.Top.Simulation;

namespace XuanYu.Editor.UI;

internal sealed partial class SimulationTimelinePanel : Border
{
    private readonly Workbench _wb;
    private readonly SimulationMenu _menu;
    private readonly EditorSimulationTimeline _binding = new();
    private readonly EditorTimelineView _view = new();
    private readonly EditorTimelineScroll _scroll = new();
    private readonly Button _fold = new(), _start, _pause, _step, _stop, _follow, _locate;
    private readonly TextBlock _live = new() { FontSize = 11, Foreground = EditorTheme.TextSub,
        VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly Grid _content;
    public bool IsFolded { get; private set; }
    public event Action? FoldChanged;

    public SimulationTimelinePanel(Workbench wb, SimulationMenu menu)
    {
        _wb = wb; _menu = menu;
        Background = EditorTheme.PanelBg;
        _start = EditorTimelineChrome.Button("开始", EditorTimelineChrome.PlayGlyph, menu.Start);
        _pause = EditorTimelineChrome.Button("暂停", EditorTimelineChrome.PauseGlyph, menu.TogglePause);
        _step = EditorTimelineChrome.Button("下一 Tick", EditorTimelineChrome.NextStepGlyph, NextTick);
        _stop = EditorTimelineChrome.Button("停止", EditorTimelineChrome.StopGlyph, () => { if (_wb.IsSimulating) menu.Stop(); });
        _follow = EditorTimelineChrome.Button("跟随当前时间", FollowGlyph, () => { if (menu.SeekTarget is not null) menu.PauseForTimelineSeek(); _view.Follow(); });
        _locate = new Button(); EditorControlStyles.ApplyButton(_locate);
        _locate.Click += (_, _) => OpenLocation();
        _fold.Click += (_, _) => ToggleFold();
        SetFoldIcon();
        var toolbar = BuildToolbar(menu);
        _content = new Grid { RowDefinitions = new("*,6") };
        var scrollHost = new Grid { ColumnDefinitions = new($"{EditorTimelineChrome.TrackWidth},*") };
        Grid.SetColumn(_scroll, 1); scrollHost.Children.Add(_scroll);
        Grid.SetRow(scrollHost, 1); _content.Children.Add(_view); _content.Children.Add(scrollHost);
        var root = new Grid { RowDefinitions = new($"{EditorTimelineChrome.ToolbarHeight},*") };
        Grid.SetRow(_content, 1); root.Children.Add(toolbar); root.Children.Add(_content); Child = root;
        _scroll.PositionChanged += _view.ScrollTo;
        _view.ViewChanged += RefreshCaption;
        _view.SeekStarted += menu.PauseForTimelineSeek;
        menu.TimelineCursor = () => _view.Window.CursorTick;
        _view.EventsPicked += OpenEventDetails;
        _view.MechanismsPicked += OpenMechanismDetails;
        Refresh();
    }

    private void SetFoldIcon() => EditorTimelineChrome.Icon(_fold,
        IsFolded ? "展开时间轴" : "折叠时间轴", EditorSvgGeometry.Parse(EditorTimelineChrome.FoldGlyph(IsFolded)));

    internal void ToggleFold()
    {
        IsFolded = !IsFolded; SetFoldIcon();
        _content.IsVisible = !IsFolded;
        FoldChanged?.Invoke();
    }

    public void Refresh()
    {
        var session = _wb.Simulation;
        _start.IsVisible = !session.IsRunning;
        _pause.IsVisible = session.IsRunning;
        EditorTimelineChrome.Icon(_pause, session.IsPaused ? "恢复" : "暂停",
            EditorSvgGeometry.Parse(session.IsPaused ? EditorTimelineChrome.PlayGlyph : EditorTimelineChrome.PauseGlyph));
        TopToolRow.Paint(_pause, session.IsRunning && !session.IsPaused && session.Fault is null);
        RefreshTime(); RefreshCaption();
    }

    public void RefreshTime()
    {
        bool atLive = _binding.Window.CursorTick == _binding.Window.LiveTick;
        bool changed = _binding.Refresh(_wb.Simulation);
        var session = _wb.Simulation;
        if (session.IsRunning && (!session.IsPaused || (atLive && changed)))
            changed |= _binding.Window.TrackPlayback(_menu.SeekTarget);
        bool reset = !ReferenceEquals(_view.Window, _binding.Window);
        bool eventsChanged = _events.Refresh(_wb.Simulation);
        _binding.Window.SetContentEnd(_events.LastDueTick);
        if (eventsChanged || reset) RefreshEvents(reset);
        _view.SetMechanisms(_wb.RunMechanismTracks, session.MechanismHistory);
        _view.SetHistoryStart(session.OldestHistoryTick);
        if (changed || eventsChanged || reset) _view.BindWindow(_binding.Window);
    }
}