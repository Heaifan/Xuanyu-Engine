namespace XuanYu.Runtime;

public sealed partial class XyrEventQueue
{
    public XyrScheduledEvent[] GetScheduledEvents() =>
        _order.Select(item => _entries[item.Id].Info).ToArray();

    public bool TryDescribePayload(long id, out string json)
    {
        if (_entries.TryGetValue(id, out var entry))
        {
            json = entry.Describe();
            return true;
        }
        json = string.Empty;
        return false;
    }
}