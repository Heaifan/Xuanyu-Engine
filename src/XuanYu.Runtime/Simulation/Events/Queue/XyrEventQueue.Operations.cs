namespace XuanYu.Runtime;

public sealed partial class XyrEventQueue
{
    public bool TryGet(long id, out XyrScheduledEvent info)
    {
        if (_entries.TryGetValue(id, out var entry))
        {
            info = entry.Info;
            return true;
        }
        info = default;
        return false;
    }

    public bool Cancel(long id)
    {
        if (!_entries.TryGetValue(id, out var entry))
            return false;
        Remove(entry);
        return true;
    }

    public bool Reschedule(long id, long dueTick)
    {
        ValidateDueTick(dueTick);
        if (!_entries.TryGetValue(id, out var entry))
            return false;
        _order.Remove((entry.Info.DueTick, id));
        _entries[id] = entry with { Info = entry.Info with { DueTick = dueTick } };
        _order.Add((dueTick, id));
        Revision++;
        return true;
    }

    private void Remove(Entry entry)
    {
        _order.Remove((entry.Info.DueTick, entry.Info.Id));
        _entries.Remove(entry.Info.Id);
        Revision++;
    }
}