using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvTimelineView : EditorTimelineSurface
{
    private const double Header = TimeHeaderHeight, Lane = EditorTimelineChrome.TrackHeight, TimelineNames = EditorTimelineChrome.TrackWidth, Pad = 12;
    private double Names => _namesOnly ? Math.Max(1, Bounds.Width) : TimelineNames;
    private const double KeyRadius = 8, SummaryRadius = 7, KeyHitRadius = KeyRadius + 3;
    private double _scrollY;
    private double HeaderBottom => _scrollY + Header;
    private double _viewportHeight = double.PositiveInfinity;
    private int FirstDrawRow => Math.Clamp((int)Math.Floor(_scrollY / Lane), 0, _rows.Count);
    private int EndDrawRow => double.IsFinite(_viewportHeight)
        ? Math.Clamp((int)Math.Ceiling((_scrollY + _viewportHeight) / Lane) + 1, FirstDrawRow, _rows.Count) : _rows.Count;
    public void SetScrollOffset(double y, double height)
    { _scrollY = Math.Max(0, y); _viewportHeight = height > 0 ? height : double.PositiveInfinity; InvalidateVisual(); }
    private IReadOnlyList<XyvTimelineChannel> _channels = [];
    private double _duration = 1, _position, _dragStart, _dragDelta, _dragAnchor;
    private int _selected = -1;
    private readonly HashSet<(int Row, int Key)> _keys = [];
    private bool _scrubbing, _dragging, _boxing;
    private Point _boxStart, _boxEnd;
    public XyvTimelineChannel? SelectedChannel => _selected < 0 ? null : _channels[_selected];
    public int[] SelectedKeys => _keys.Where(k => k.Row == _selected).Select(k => k.Key).Order().ToArray();
    public Dictionary<int, int[]> Selection => _keys.GroupBy(k => k.Row).ToDictionary(g => _channels[g.Key].SourceIndex, g => g.Select(k => k.Key).Order().ToArray());
    public int SelectionCount => _keys.Count;
    public event Action<double>? Seek;
    public event Action<int, int>? ChannelSelected;
    public event Action<double, double>? KeysMoved;
    public event Action<KeyEventArgs>? EditKeyDown;
    public XyvTimelineView()
    {
        ClipToBounds = true; Focusable = true;
        PointerCaptureLost += (_, _) => ResetGesture();
        _edgeTimer.Tick += (_, _) => AdvanceEdgeGesture();
        DetachedFromVisualTree += (_, _) => ResetGesture();
    }
    public void Bind(XyvPlayback playback, XyvDocument document, bool reset)
    {
        bool fit = reset || _channels.Count == 0 || _viewDuration >= _duration;
        ResetGesture(); _channels = playback.Channels; _duration = Math.Max(.001, playback.Duration);
        _selected = -1; _keys.Clear(); _position = 0;
        BindVisibility(document, reset); BindTree(document, playback, reset);
        if (fit) FitTime(); else SetTimeWindow(_viewStart, _viewDuration);
    }
    public void Select(int source, IEnumerable<double> times) => Select(source, new Dictionary<int, double[]> { [source] = times.ToArray() });
    public void Select(int source, IReadOnlyDictionary<int, double[]> times)
    {
        _selected = _channels.ToList().FindIndex(c => c.SourceIndex == source); _keys.Clear(); _nameSelection.Clear();
        if (_selected >= 0) _nameSelection.Add(_selected);
        for (int row = 0; row < _channels.Count; row++)
            if (TrackVisible(row) && times.TryGetValue(_channels[row].SourceIndex, out var list))
                for (int k = 0; k < _channels[row].KeySeconds.Count; k++)
                    if (list.Any(t => Math.Abs(t - _channels[row].KeySeconds[k]) < 1e-7)) _keys.Add((row, k));
        RevealSelected(); NotifySelection();
    }
    public void SelectAllKeys()
    { if (SelectedChannel is { } c && TrackVisible(_selected)) { _keys.Clear(); for (int k = 0; k < c.KeySeconds.Count; k++) _keys.Add((_selected, k)); NotifySelection(); } }
    private void NotifySelection()
    {
        if (_keys.Count > 0 && SelectedKeys.Length == 0) _selected = _keys.Min(k => k.Row);
        if (SelectedChannel is { } c) ChannelSelected?.Invoke(c.SourceIndex, SelectedKeys.FirstOrDefault(-1));
        else ChannelSelected?.Invoke(-1, -1);
        InvalidateVisual();
    }
    public void SetPosition(double seconds) { _position = seconds; InvalidateVisual(); }
    private double Span => Math.Max(1, Bounds.Width - Names - 2 * Pad);
    private double X(double seconds) => Names + Pad + (seconds - _viewStart) / _viewDuration * Span;
    private double Time(double x) => Math.Clamp(_viewStart + (x - Names - Pad) / Span * _viewDuration, 0, _duration);
    private double Y(int row) => Header + row * Lane + Lane / 2;
    protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); EditKeyDown?.Invoke(e); }
    private void ResetGesture()
    { _edgeTimer.Stop(); _scrubbing = _dragging = _boxing = _middlePan = false; _dragDelta = 0; InvalidateVisual(); }
}