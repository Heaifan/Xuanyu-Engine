using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public sealed record XylExperimentRecordInfo(Guid Id, string Name, DateTimeOffset? CreatedAt, bool Pinned = false);
public sealed record XylExperimentRecord(XylExperimentRecordInfo Info, XylExperimentSessionState Configuration,
    XylExperimentResult Result);

public sealed class XylExperimentHistory
{
    private readonly List<XylExperimentRecord> _records = [];
    public IReadOnlyList<XylExperimentRecord> Records => _records.AsReadOnly();
    public XylExperimentRecord? Active { get; private set; }
    public long Revision { get; private set; }

    public void Clear() { _records.Clear(); Active = null; Revision++; }

    public void Restore(XylExperimentAsset asset)
    {
        Clear();
        _records.AddRange(asset.History ?? []);
        if (asset.Result is not { } result) return;
        var info = asset.ActiveRecord ?? new(Guid.NewGuid(), "导入的实验结果", null);
        Active = new(info, asset.ResultConfiguration ?? asset.Configuration, result);
        _records.Add(Active);
    }

    public void Append(XylExperimentSessionState state, XylExperimentResult result, DateTimeOffset time)
    {
        string name = "实验 " + time.ToLocalTime().ToString("MM-dd HH:mm:ss");
        var record = new XylExperimentRecord(new(Guid.NewGuid(), name, time), state, result);
        _records.Add(record); Active = record; Revision++;
    }

    public void Select(Guid id)
    {
        var record = Find(id);
        if (ReferenceEquals(record, Active)) return;
        Active = record; Revision++;
    }

    public void Rename(Guid id, string name)
    {
        name = name.Trim();
        if (name.Length == 0) throw new ArgumentException("记录名称不能为空。");
        var record = Find(id);
        if (record.Info.Name != name) Replace(record, record.Info with { Name = name });
    }

    public void SetPinned(Guid id, bool pinned)
    {
        var record = Find(id);
        if (record.Info.Pinned != pinned) Replace(record, record.Info with { Pinned = pinned });
    }

    public void Remove(Guid id)
    {
        var record = Find(id);
        if (record.Info.Pinned) throw new InvalidOperationException("请先取消保留标记。");
        _records.Remove(record);
        if (ReferenceEquals(Active, record)) Active = _records.LastOrDefault();
        Revision++;
    }

    public XylExperimentAsset Capture(XylExperimentSession session, XylExperimentLayout layout) =>
        new(session.State, layout, session.Result, session.ResultIsStale ? session.ResultState : null,
            Active?.Info, _records.Where(r => r.Info.Id != Active?.Info.Id).ToArray());

    private XylExperimentRecord Find(Guid id) => _records.Single(r => r.Info.Id == id);

    private void Replace(XylExperimentRecord record, XylExperimentRecordInfo info)
    {
        var next = record with { Info = info };
        _records[_records.IndexOf(record)] = next;
        if (ReferenceEquals(Active, record)) Active = next;
        Revision++;
    }
}