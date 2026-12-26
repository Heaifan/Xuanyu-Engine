using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Top.Simulation;

namespace XuanYu.Editor.UI;

internal sealed partial class SimulationTimelinePanel
{
    private const string FollowGlyph = "M1 7H5V4H7V1H9V4H11V7H15V9H11V12H9V15H7V12H5V9H1Z";
    private readonly ComboBox _speed = new() { MinWidth = 64, Height = EditorTimelineChrome.ButtonSize };
    private readonly TextBlock _range = new() { FontSize = 11, Foreground = EditorTheme.TextSub,
        Width = 156, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis,
        VerticalAlignment = VerticalAlignment.Center };

    private Control BuildToolbar(SimulationMenu menu)
    {
        var tools = EditorTimelineChrome.Commands();
        var tab = new Button { Content = "时间轴" }; TopToolRow.StyleButton(tab); TopToolRow.Paint(tab, true);
        tab.Click += (_, _) => { if (IsFolded) ToggleFold(); else _view.Focus(); };
        tools.Children.Add(tab); tools.Children.Add(_eventFilter); tools.Children.Add(_follow);
        EditorTimelineChrome.Icon(_eventFilter, "筛选预约事件", EditorSvgGeometry.Parse("M2 2H14L9 8V14L7 12V8Z"));
        _eventFilter.Click += (_, _) => OpenEventFilter();
        tools.Children.Add(EditorTimelineChrome.Button("缩小", EditorTimelineChrome.ZoomOutGlyph, () => _view.Zoom(1.25)));
        tools.Children.Add(EditorTimelineChrome.Button("放大", EditorTimelineChrome.ZoomInGlyph, () => _view.Zoom(.8)));
        tools.Children.Add(EditorTimelineChrome.Button("适合", EditorTimelineChrome.FitGlyph, _view.Fit));
        tools.Children.Add(_live);
        return EditorTimelineChrome.Toolbar(tools, BuildTransport(), BuildTimeControls(menu), _fold);
    }

    private Panel BuildTimeControls(SimulationMenu menu)
    {
        var tools = EditorTimelineChrome.Commands();
        _locate.Width = _locate.MinWidth = 130; _locate.Height = EditorTimelineChrome.ButtonSize;
        tools.Children.Add(_locate); tools.Children.Add(_range);
        _speed.ItemsSource = SimulationMenu.SpeedOptions.Select(v => $"{v}×").ToArray();
        _speed.SelectionChanged += (_, _) =>
        {
            if (_wb.IsSimulating && _speed.SelectedIndex >= 0 && _wb.Simulation.Speed != SimulationMenu.SpeedOptions[_speed.SelectedIndex])
                menu.SetSpeed(SimulationMenu.SpeedOptions[_speed.SelectedIndex]);
        };
        tools.Children.Add(_speed);
        return tools;
    }

    private void RefreshCaption()
    {
        var window = _view.Window;
        var session = _wb.Simulation;
        string status = !session.IsRunning ? "已停止" : session.Fault is not null ? "故障" : session.IsPaused ? "已暂停" : "运行中";
        if (_menu.SeekTarget is not null) status = "推进至目标";
        _live.Text = $"{status}  ·  当前 {window.SecondsLabel(window.LiveTick, precise: true)}  ·  Tick {window.LiveTick}";
        string mode = window.CursorTick == window.LiveTick ? "当前" : "目标";
        _locate.Content = $"{mode} {window.SecondsLabel(window.CursorTick, precise: true)}";
        ToolTip.SetTip(_locate, $"定位目标时间 · Tick {window.CursorTick}");
        _range.Text = FormattableString.Invariant($"视窗 {window.Start / window.TickRate:0.000}–{(window.Start + window.Span) / window.TickRate:0.000} s");
        ToolTip.SetTip(_range, _range.Text);
        _speed.IsVisible = session.IsRunning;
        int index = Array.IndexOf(SimulationMenu.SpeedOptions, session.Speed);
        if (_speed.SelectedIndex != index) _speed.SelectedIndex = index;
        _scroll.Refresh((double)window.Start, (double)window.Span, (double)window.NavigationExtent);
        ToolTip.SetTip(_live, _live.Text);
        TopToolRow.Paint(_follow, window.IsFollowing);
        TopToolRow.Paint(_eventFilter, _events.TypeFilter.Length != 0 || _events.SourceFilter.Length != 0);
        ToolTip.SetTip(_eventFilter, $"筛选预约事件（{_events.Visible.Count}/{_events.All.Count}）");
    }

    private void OpenLocation()
    {
        var input = new TextBox { Text = $"Tick {_view.Window.CursorTick}", MinWidth = 220 };
        var message = new TextBlock { Text = "输入 12s、Tick N、hh:mm:ss 或 d.hh:mm:ss", Foreground = EditorTheme.TextSub };
        var confirm = new Button { Content = "定位", HorizontalAlignment = HorizontalAlignment.Right };
        EditorControlStyles.ApplyButton(confirm);
        EditorPrimaryButtonStyle.Apply(confirm);
        var dialog = new CenteredEditorDialog { Title = "定位模拟时间", Content = new StackPanel
            { Spacing = 6, Children = { message, input, confirm } } };
        void Apply()
        {
            if (_view.TryLocate(input.Text)) dialog.Hide();
            else message.Text = "请输入有效的非负秒数（如 12s）、Tick 或累计时间。";
        }
        confirm.Click += (_, _) => Apply();
        input.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { e.Handled = true; Apply(); }
            else if (e.Key == Key.Escape) { e.Handled = true; dialog.Hide(); }
        };
        dialog.ShowAt(_locate);
    }
}