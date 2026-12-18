namespace XuanYu.Runtime;

public sealed partial class SimulationSession
{
    private readonly HashSet<string> _eventMechanismIds = new(StringComparer.Ordinal);
    private readonly List<(string Id, Func<IDisposable> Bind)> _eventMechanisms = [];
    private readonly List<IDisposable> _eventMechanismSubscriptions = [];

    public void RegisterEventMechanism<T>(XyrMechanismDefinition definition,
        Func<XyrMechanismContext, XyrEvent<T>, XyrMechanismResult> execute) where T : notnull
        => RegisterFilteredEventMechanism(definition, execute, null);

    private void RegisterFilteredEventMechanism<T>(XyrMechanismDefinition definition,
        Func<XyrMechanismContext, XyrEvent<T>, XyrMechanismResult> execute, Func<XyrEvent<T>, bool>? filter) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(execute);
        if (IsRunning) throw new InvalidOperationException("请在开始模拟前注册事件机制。");
        if (!_eventMechanismIds.Add(definition.Id))
            throw new ArgumentException($"事件机制标识重复：{definition.Id}", nameof(definition));
        _eventMechanisms.Add((definition.Id, () => SubscribeEventMechanism(definition, execute, filter)));
    }

    private IDisposable SubscribeEventMechanism<T>(XyrMechanismDefinition definition,
        Func<XyrMechanismContext, XyrEvent<T>, XyrMechanismResult> execute, Func<XyrEvent<T>, bool>? filter) where T : notnull
    {
        var world = RequireWorld(); var random = Random.GetStream("event/" + definition.Id);
        var bus = EventBus; var queue = EventQueue;
        return bus.Subscribe<T>(value =>
        {
            if (filter is not null && !filter(value)) return;
            ExecuteMechanism(new XyrMechanismContext(definition, world, value.Tick, TickRate, null, random, bus, queue),
                context => execute(context, value));
        });
    }

    private void BindEventMechanisms()
    {
        foreach (var entry in _eventMechanisms) _eventMechanismSubscriptions.Add(entry.Bind());
    }

    private void UnbindEventMechanisms()
    {
        foreach (var subscription in _eventMechanismSubscriptions) subscription.Dispose();
        _eventMechanismSubscriptions.Clear();
    }
}