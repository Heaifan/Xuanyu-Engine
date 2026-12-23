using Avalonia;
using Avalonia.Media;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorTimelineView
{
    private (string Id, string Name, bool IsEvent)[] _mechanismTracks = [];
    private XyrMechanismExecution[] _mechanismRecords = [];
    private XyrMechanismExecution? _selectedMechanism;
    private double _trackOffset;
    private bool _mechanismsExpanded = true;
    public event Action<string, bool, IReadOnlyList<XyrMechanismExecution>>? MechanismsPicked;
    private int TrackCount => !_tracksExpanded ? 1 : 5 + (_mechanismsExpanded ? _mechanismTracks.Length : 0);
    private double RowTop(int row) => TimeHeaderHeight + row * Track - _trackOffset;
    private int RowAt(double y) => (int)Math.Floor((y - TimeHeaderHeight + _trackOffset) / Track);
    private double MaxTrackOffset => Math.Max(0, TrackCount * Track
        - Math.Max(0, Bounds.Height - TimeHeaderHeight));

    public void SetMechanisms(IReadOnlyList<(string Id, string Name, bool IsEvent)> tracks,
        IEnumerable<XyrMechanismExecution> records)
    {
        var next = records.ToArray();
        if (_mechanismTracks.SequenceEqual(tracks) && _mechanismRecords.SequenceEqual(next)) return;
        _mechanismTracks = tracks.ToArray(); _mechanismRecords = next;
        if (_selectedMechanism is { } selected && !next.Contains(selected)) _selectedMechanism = null;
        _trackOffset = Math.Min(_trackOffset, MaxTrackOffset);
        InvalidateVisual();
    }

    private static void DrawMechanismDiamond(DrawingContext context, double x, double y, IBrush fill)
    {
        var shape = new StreamGeometry();
        using (var g = shape.Open())
        {
            g.BeginFigure(new Point(x, y - 6), true); g.LineTo(new Point(x + 6, y));
            g.LineTo(new Point(x, y + 6)); g.LineTo(new Point(x - 6, y)); g.EndFigure(true);
        }
        context.DrawGeometry(fill, new Pen(EditorTheme.PanelBg, 1), shape);
    }

    private void ScrollTracks(double delta)
    {
        _trackOffset = Math.Clamp(_trackOffset - delta * Track, 0, MaxTrackOffset);
        InvalidateVisual();
    }

    private IEnumerable<XyrMechanismExecution> VisibleMechanisms(string id) => _mechanismRecords.Where(e =>
        e.MechanismId == id && e.Tick >= _window.Start && e.Tick <= _window.Start + _window.Span);

    private bool TryPickMechanism(Point point, int clicks)
    {
        if (!_tracksExpanded || !_mechanismsExpanded || point.Y < TimeHeaderHeight) return false;
        int row = RowAt(point.Y) - 5;
        if (row < 0 || row >= _mechanismTracks.Length) return false;
        var hits = VisibleMechanisms(_mechanismTracks[row].Id)
            .Where(e => Math.Abs(X(e.Tick) - point.X) <= 8).ToArray();
        if (hits.Length == 0) return false;
        _selectedMechanism = hits[0]; LocateTick(hits[0].Tick);
        if (clicks == 2) MechanismsPicked?.Invoke(_mechanismTracks[row].Name, _mechanismTracks[row].IsEvent, hits);
        return true;
    }

    private void DrawMechanismMarkers(DrawingContext context)
    {
        if (!_tracksExpanded || !_mechanismsExpanded) return;
        using (context.PushClip(new Rect(Names, TimeHeaderHeight, Bounds.Width - Names,
            Bounds.Height - TimeHeaderHeight)))
        for (int i = 0; i < _mechanismTracks.Length; i++)
        {
            double y = RowTop(i + 5) + Track / 2;
            if (y + 7 < TimeHeaderHeight || y - 7 > Bounds.Height) continue;
            foreach (var item in VisibleMechanisms(_mechanismTracks[i].Id))
            {
                double x = X(item.Tick);
                var fill = _selectedMechanism == item ? EditorTheme.Accent : EditorTheme.TextSub;
                if (_mechanismTracks[i].IsEvent) DrawMechanismDiamond(context, x, y, fill);
                else context.DrawEllipse(fill, new Pen(EditorTheme.PanelBg, 1), new Rect(x - 5, y - 5, 10, 10));
            }
        }
    }
}