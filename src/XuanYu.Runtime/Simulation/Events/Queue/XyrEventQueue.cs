namespace XuanYu.Runtime;

public sealed partial class XyrEventQueue
{
    private readonly XyrEventBus _bus;
    private readonly SortedSet<(long Tick, long Id)> _order = new();
    private readonly Dictionary<long, Entry> _entries = new();
    private long _lastId;
    private bool _advancing;

    public long CurrentTick { get; private set; }
    public int Count => _entries.Count;
    public long Revision { get; private set; }

    public XyrEventQueue(XyrEventBus bus)
    {
        ArgumentNullException.ThrowIfNull(bus);
        _bus = bus;
    }

    public long ScheduleAt<T>(long dueTick, Guid? sourceId, T data) where T : notnull
    {
        ValidateDueTick(dueTick);
        ArgumentNullException.ThrowIfNull(data);
        var id = checked(++_lastId);
        var info = new XyrScheduledEvent(id, dueTick, sourceId, typeof(T));
        var entry = new Entry(info, tick => _bus.Publish(tick, sourceId, data),
            () => System.Text.Json.JsonSerializer.Serialize(data));
        _entries.Add(id, entry);
        _order.Add((dueTick, id));
        Revision++;
        return id;
    }

    public long ScheduleAfter<T>(long delayTicks, Guid? sourceId, T data) where T : notnull
    {
        ArgumentOutOfRangeException.ThrowIfNegative(delayTicks);
        return ScheduleAt(checked(CurrentTick + delayTicks), sourceId, data);
    }

    public void AdvanceTo(long targetTick)
    {
        ValidateDueTick(targetTick);
        if (_advancing)
            throw new InvalidOperationException("不可在时间事件分发期间递归推进时间。");
        _advancing = true;
        try
        {
            DispatchDue(targetTick);
            CurrentTick = targetTick;
        }
        finally
        {
            _advancing = false;
        }
    }

    private void DispatchDue(long targetTick)
    {
        while (_order.Count != 0)
        {
            var next = _order.Min;
            if (next.Tick > targetTick)
                return;
            var entry = _entries[next.Id];
            Remove(entry);
            CurrentTick = next.Tick;
            entry.Dispatch(next.Tick);
            _dispatched?.Add(entry.Info);
        }
    }

    private void ValidateDueTick(long tick)
    {
        if (tick < CurrentTick)
            throw new ArgumentOutOfRangeException(nameof(tick), "事件时间不可早于当前模拟 Tick。");
    }

    internal sealed record Entry(XyrScheduledEvent Info, Action<long> Dispatch, Func<string> Describe);
}