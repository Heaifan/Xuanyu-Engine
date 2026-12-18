using XuanYu.World;

namespace XuanYu.Runtime;

internal sealed class XyrScheduler
{
    private sealed record Entry(string Id, int PeriodTicks, int Order,
        Action<XyrTickContext> Execute);

    private readonly List<Entry> _entries = [];

    public void Register(string id, int periodTicks, int order, Action<XyrTickContext> execute)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(periodTicks);
        ArgumentNullException.ThrowIfNull(execute);
        if (_entries.Any(entry => entry.Id == id))
            throw new ArgumentException($"机制标识重复：{id}", nameof(id));

        var entry = new Entry(id, periodTicks, order, execute);
        // 同优先级按注册顺序执行。
        int index = _entries.FindIndex(item => item.Order > order);
        if (index < 0) _entries.Add(entry);
        else _entries.Insert(index, entry);
    }

    public void Remove(string id) => _entries.RemoveAll(entry => entry.Id == id);

    public void Execute(WorldScene world, long tick, int tickRate, XyrRandomService random)
    {
        foreach (var entry in _entries)
            if (tick % entry.PeriodTicks == 0)
                entry.Execute(new XyrTickContext(world, tick, entry.PeriodTicks, tickRate,
                    new XyrRandomStream(random, "mechanism/" + entry.Id)));
    }
}