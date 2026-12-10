namespace XuanYu.Runtime;

public sealed partial class XyrEventQueue
{
    private List<XyrScheduledEvent>? _dispatched;
    private long _historyOffset;
    internal sealed record Checkpoint(long Tick, long LastId, Entry[] Entries, long DispatchCount);

    internal void EnableHistory() => _dispatched = new();

    public XyrScheduledEvent[] GetDispatchedEvents() => _dispatched?.ToArray() ?? [];

    internal Checkpoint CaptureCheckpoint() => new(CurrentTick, _lastId,
        _entries.Values.ToArray(), _historyOffset + _dispatched!.Count);

    internal void TrimDispatched(long beforeCount, long firstTick)
    {
        int limit = (int)(beforeCount - _historyOffset), count = 0;
        var events = _dispatched!;
        while (count < limit && events[count].DueTick < firstTick) count++;
        if (count == 0) return;
        events.RemoveRange(0, count);
        _historyOffset += count;
    }

    internal void RestoreCheckpoint(Checkpoint checkpoint)
    {
        _entries.Clear(); _order.Clear();
        foreach (var entry in checkpoint.Entries)
        {
            _entries.Add(entry.Info.Id, entry);
            _order.Add((entry.Info.DueTick, entry.Info.Id));
        }
        CurrentTick = checkpoint.Tick; _lastId = checkpoint.LastId;
        int keep = (int)(checkpoint.DispatchCount - _historyOffset);
        _dispatched!.RemoveRange(keep, _dispatched.Count - keep);
        // Revision 是 UI 缓存版本，不是模拟历史编号，恢复时必须前进。
        Revision++;
    }
}