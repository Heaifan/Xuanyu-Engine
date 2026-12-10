using XuanYu.Runtime;

namespace XuanYu.Editor.Timeline;

public sealed class EditorSimulationEvents
{
    private XyrEventQueue? _queue;
    private long _revision = -1;
    private string _typeFilter = "", _sourceFilter = "";
    public IReadOnlyList<XyrScheduledEvent> All { get; private set; } = [];
    public IReadOnlyList<XyrScheduledEvent> Visible { get; private set; } = [];
    private IReadOnlyList<XyrScheduledEvent> _history = [];
    public IReadOnlyList<XyrScheduledEvent> VisibleHistory { get; private set; } = [];
    public long LastDueTick => All.Count == 0 ? 0 : All[^1].DueTick;
    public string TypeFilter => _typeFilter;
    public string SourceFilter => _sourceFilter;

    public bool Refresh(SimulationSession session)
    {
        var queue = session.IsRunning ? session.EventQueue : null;
        long revision = queue?.Revision ?? -1;
        if (ReferenceEquals(_queue, queue) && _revision == revision) return false;
        _queue = queue; _revision = revision;
        All = queue?.GetScheduledEvents() ?? [];
        _history = queue?.GetDispatchedEvents() ?? [];
        ApplyFilter();
        return true;
    }

    public void SetFilter(string type, string source)
    {
        _typeFilter = type.Trim(); _sourceFilter = source.Trim();
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        Visible = All.Where(Matches).ToArray();
        VisibleHistory = _history.Where(Matches).ToArray();
    }

    private bool Matches(XyrScheduledEvent item) =>
        (item.EventType.FullName ?? item.EventType.Name).Contains(_typeFilter, StringComparison.OrdinalIgnoreCase) &&
        (item.SourceId?.ToString() ?? "").Contains(_sourceFilter, StringComparison.OrdinalIgnoreCase);

    public long? FindEventTick(long cursor, bool next, long? oldestHistory)
    {
        IEnumerable<XyrScheduledEvent> history = oldestHistory is long oldest
            ? VisibleHistory.Where(item => item.DueTick >= oldest) : [];
        var ticks = Visible.Concat(history).Select(item => (long?)item.DueTick);
        return next ? ticks.Where(tick => tick > cursor).Min() : ticks.Where(tick => tick < cursor).Max();
    }

    public bool TryDescribePayload(long id, out string json)
    {
        if (_queue is not null) return _queue.TryDescribePayload(id, out json);
        json = string.Empty;
        return false;
    }
}