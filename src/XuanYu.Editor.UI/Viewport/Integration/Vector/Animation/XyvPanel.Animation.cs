using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Right;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly XyvTimelineView _animationTracks = new();
    private readonly TextBlock _animationIssues = Hint("");
    private readonly TextBlock _animationSummary = Hint("");
    private readonly ContentControl _animationChannelInfo = new();
    private readonly Button _animationTime = new() { Content = "0.000 / 0.000 s" };
    private readonly CheckBox _animationLoop = new() { Content = "循环" };
    private readonly ComboBox _animationSpeed = new() { ItemsSource = new[] { "0.25×", "0.5×", "1×", "2×", "4×" }, SelectedIndex = 2 };
    private readonly Button _animationPlay = new() { Content = "播放" };
    private readonly Button _animationPause = new() { Content = "暂停" };
    private readonly Button _animationStop = new() { Content = "停止" };
    private readonly Button _animationLayers = new() { Content = "图层" };
    private readonly Button _animationLibrary = new() { Content = "图形资源库" };
    private Control BuildRig()
    {
        var tabs = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        foreach (var b in new[] { _animationLayers, _animationLibrary }) { StyleButton(b); tabs.Children.Add(b); }
        _animationLayers.Click += (_, _) => ShowAnimationLayers(true);
        _animationLibrary.Click += (_, _) => ShowAnimationLayers(false);
        return tabs;
    }
    private Control BuildRigInspector()
    {
        var body = EditorInspectorStyles.CreateBody();
        body.Children.Add(_animationInspectorHeader);
        body.Children.Add(BuildChannelAuthoring()); body.Children.Add(_animationChannelInfo); body.Children.Add(BuildKeyInspector());
        return Section("属性检查器", EditorInspectorStyles.Scroll(body));
    }
    private Control BuildTimeline()
    {
        var body = new Grid { RowDefinitions = new("34,*") };
        var controls = new Grid { ColumnDefinitions = new("*,Auto,*"), Background = EditorTheme.PanelHeaderBg };
        var transport = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        SetTransportIcon(_animationPlay, "M4 2 L13 8 4 14 Z", "播放");
        SetTransportIcon(_animationPause, "M4 2 H7 V14 H4 Z M9 2 H12 V14 H9 Z", "暂停");
        SetTransportIcon(_animationStop, "M3 3 H13 V13 H3 Z", "停止并回到起点");
        transport.Children.Add(KeyTool("M2 3 H4 V13 H2 Z M13 3 L5 8 13 13 Z", "上一个关键帧", () => JumpKey(false)));
        transport.Children.Add(_animationPlay); transport.Children.Add(_animationPause); transport.Children.Add(_animationStop);
        transport.Children.Add(KeyTool("M12 3 H14 V13 H12 Z M3 3 L11 8 3 13 Z", "下一个关键帧", () => JumpKey(true)));
        var settings = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4,
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
        settings.Children.Add(KeyTool("M3 7 H13 V9 H3 Z", "缩小时间轴 (Ctrl+滚轮)", () => ZoomAnimationWorkspace(1.25)));
        settings.Children.Add(KeyTool("M7 2 H9 V7 H14 V9 H9 V14 H7 V9 H2 V7 H7 Z", "放大时间轴 (Ctrl+滚轮)", () => ZoomAnimationWorkspace(.8)));
        settings.Children.Add(KeyTool("M2 2 H6 V4 H4 V6 H2 Z M10 2 H14 V6 H12 V4 H10 Z M2 10 H4 V12 H6 V14 H2 Z M12 10 H14 V14 H10 V12 H12 Z", "适合当前工作区", FitAnimationWorkspace));
        settings.Children.Add(_animationLoop); settings.Children.Add(_animationSpeed);
        ConfigureTimeInput();
        Place(controls, BuildKeyTools(), 0); Place(controls, transport, 0, 1); Place(controls, settings, 0, 2);
        _animationPlay.Click += (_, _) => StartAnimation();
        _animationPause.Click += (_, _) => PauseAnimation();
        _animationStop.Click += (_, _) => { PauseAnimation(); SeekAnimation(0); };
        _animationTimer.Tick += (_, _) => AdvanceAnimation();
        DetachedFromVisualTree += (_, _) => PauseAnimation();
        Place(body, controls, 0);
        _animationTracks.Seek += t => { PauseAnimation(); SeekAnimation(t); };
        _animationTracks.ChannelSelected += (i, key) => Run(() => ChannelSelectionChanged(i, key));
        _animationTracks.KeysMoved += (delta, destination) => Run(() => MoveKeys(delta, destination));
        _animationTracks.EditKeyDown += OnTimelineKey;
        _animationTracks.MoveRange = selection => _playback!.GetCurveMoveRange(selection);
        _animationTracks.MenuRequested += OpenKeyMenu;
        _curveView.MenuRequested += OpenKeyMenu;
        var scroll = new ScrollViewer { Content = _animationTracks,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
        scroll.ScrollChanged += (_, _) => _animationTracks.SetScrollOffset(scroll.Offset.Y, scroll.Viewport.Height);
        scroll.SizeChanged += (_, _) => _animationTracks.SetScrollOffset(scroll.Offset.Y, scroll.Viewport.Height);
        return BuildAnimationWorkspace(body, scroll);
    }
    private static void SetTransportIcon(Button button, string path, string tooltip)
    {
        StyleButton(button); button.Width = 34; button.Height = 28;
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.VerticalContentAlignment = VerticalAlignment.Center;
        button.Content = new PathIcon { Data = Geometry.Parse(path), Width = 16, Height = 16 };
        ToolTip.SetTip(button, tooltip);
        Avalonia.Automation.AutomationProperties.SetName(button, tooltip);
    }
}