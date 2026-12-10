namespace XuanYu.Runtime;

internal sealed class XyrEventSubscription(Action unsubscribe) : IDisposable
{
    private Action? _unsubscribe = unsubscribe;

    public void Dispose()
    {
        var release = _unsubscribe;
        _unsubscribe = null;
        release?.Invoke();
    }
}