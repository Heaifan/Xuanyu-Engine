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
    private readonly Button _animationTime = new() { Content = "0.000 s" };
    private readonly TextBlock _animationRange = new() { Text = "范围 0.000–0.000 s", FontSize = 11,
        Foreground = EditorTheme.TextSub, VerticalAlignment = VerticalAlignment.Center };
    private readonly CheckBox _animationLoop = new() { Content = "循环" };
    private readonly ComboBox _animationSpeed = new() { ItemsSource = new[] { "0.25×", "0.5×", "1×", "2×", "4×" }, SelectedIndex = 2, MinWidth = 64, Height = EditorTimelineChrome.ButtonSize };
    private readonly Button _animationPlay = new() { Content = "播放" };
    private readonly Button _animationPause = new() { Content = "暂停" };
    private readonly Button _animationStop = new() { Content = "停止" };
    private readonly Button _animationLayers = new() { Content = "图层" };
    private readonly Button _animationLibrary = new() { Content = "图形资源库" };
    private Control BuildRig()
    {
        var tabs = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs };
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
        var body = new Grid { RowDefinitions = new("Auto,*") };
        var controls = EditorTimelineChrome.Commands();
        ConfigureTimeInput(); controls.Children.Add(BuildKeyTools());
        controls.Children.Add(KeyTool(EditorTimelineChrome.ZoomOutGlyph, "缩小（滚轮）", () => ZoomAnimationWorkspace(1.25)));
        controls.Children.Add(KeyTool(EditorTimelineChrome.ZoomInGlyph, "放大（滚轮）", () => ZoomAnimationWorkspace(.8)));
        controls.Children.Add(KeyTool(EditorTimelineChrome.FitGlyph, "适合当前工作区 (Home)", FitAnimationWorkspace));
        var transport = BuildAnimationTransport();
        _animationTimer.Tick += (_, _) => AdvanceAnimation();
        DetachedFromVisualTree += (_, _) => PauseAnimation();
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
        return BuildAnimationWorkspace(body, scroll, controls, transport);
    }
    private static void SetTransportIcon(Button button, string path, string tooltip) =>
        EditorTimelineChrome.Icon(button, tooltip, EditorSvgGeometry.Parse(path));
}