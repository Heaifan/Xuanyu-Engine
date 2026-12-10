using XuanYu.World;

namespace XuanYu.Runtime;

public sealed partial class SimulationSession
{
    private sealed record HistoryFrame(long Tick, WorldScene World, XyrEventQueue.Checkpoint Queue,
        long Sequence, long SubscriptionRevision, XyrRandomState RandomState);
    private LinkedList<HistoryFrame>? _history;
    private int _historyCapacity;
    public long? OldestHistoryTick => _history?.First is { } first &&
        first.Value.SubscriptionRevision == EventBus.SubscriptionRevision ? first.Value.Tick : null;

    // 仅供显式启用历史的调试会话；机制状态应保存在 World，事件数据须不可变。
    public void EnableHistory(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        RequireWorld();
        if (_history is not null) throw new InvalidOperationException("历史记录已启用。");
        _historyCapacity = capacity;
        _history = new();
        EventQueue.EnableHistory();
    }

    private void CaptureHistory(WorldScene world)
    {
        if (_history is not { } history) return;
        long revision = EventBus.SubscriptionRevision;
        if (history.Last is { } last && last.Value.SubscriptionRevision != revision) history.Clear();
        var frame = new HistoryFrame(TickCount, world.Clone(), EventQueue.CaptureCheckpoint(),
            EventBus.LastSequence, revision, Random.CaptureState());
        history.AddLast(frame);
        if (history.Count > _historyCapacity) history.RemoveFirst();
        var first = history.First!.Value;
        EventQueue.TrimDispatched(first.Queue.DispatchCount, first.Tick);
    }

    public bool TryRestoreHistory(long tick)
    {
        if (!IsRunning || !IsPaused || Fault is not null || _history is not { } history ||
            OldestHistoryTick is not long oldest || tick < oldest || tick >= TickCount) return false;
        var node = history.Last;
        while (node is not null && node.Value.Tick > tick) node = node.Previous;
        if (node is null || node.Value.Tick != tick) return false;
        var frame = node.Value;
        RunningWorld!.RestoreRuntimeSnapshot(frame.World);
        EventQueue.RestoreCheckpoint(frame.Queue);
        EventBus.RestoreSequence(frame.Sequence);
        Random.RestoreState(frame.RandomState);
        TickCount = frame.Tick;
        // 目标是完整 Tick 边界，旧墙钟累计量不能带入新的运行分支。
        _pendingTickUnits = 0m;
        while (history.Last is { } last && last.Value.Tick >= tick) history.RemoveLast();
        return true;
    }
}