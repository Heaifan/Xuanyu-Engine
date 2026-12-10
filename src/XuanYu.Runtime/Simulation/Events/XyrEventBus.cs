namespace XuanYu.Runtime;

public sealed class XyrEventBus
{
    private readonly Dictionary<Type, object> _subscriptions = new();
    private readonly Queue<Action> _pending = new();
    private bool _dispatching;

    public long LastSequence { get; private set; }
    internal long SubscriptionRevision { get; private set; }
    internal void RestoreSequence(long sequence) => LastSequence = sequence;

    public IDisposable Subscribe<T>(Action<XyrEvent<T>> handler) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(handler);
        var key = typeof(T);
        if (!_subscriptions.TryGetValue(key, out var entry))
        {
            entry = new List<Action<XyrEvent<T>>>();
            _subscriptions.Add(key, entry);
        }
        var handlers = (List<Action<XyrEvent<T>>>)entry;
        Action<XyrEvent<T>> subscription = value => handler(value);
        handlers.Add(subscription);
        SubscriptionRevision++;
        return new XyrEventSubscription(() =>
        {
            handlers.Remove(subscription);
            SubscriptionRevision++;
        });
    }

    public XyrEvent<T> Publish<T>(long tick, Guid? sourceId, T data) where T : notnull
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        ArgumentNullException.ThrowIfNull(data);
        var value = new XyrEvent<T>(++LastSequence, tick, sourceId, data);
        if (_dispatching)
        {
            _pending.Enqueue(() => Dispatch(value));
            return value;
        }
        DispatchAndDrain(value);
        return value;
    }

    private void DispatchAndDrain<T>(XyrEvent<T> value) where T : notnull
    {
        _dispatching = true;
        try
        {
            Dispatch(value);
            while (_pending.TryDequeue(out var next))
                next();
        }
        finally
        {
            _pending.Clear();
            _dispatching = false;
        }
    }

    private void Dispatch<T>(XyrEvent<T> value) where T : notnull
    {
        if (!_subscriptions.TryGetValue(typeof(T), out var entry))
            return;
        var handlers = (List<Action<XyrEvent<T>>>)entry;
        // 本次分发使用固定订阅快照，回调中的订阅变更从后续事件生效。
        foreach (var handler in handlers.ToArray())
            handler(value);
    }
}