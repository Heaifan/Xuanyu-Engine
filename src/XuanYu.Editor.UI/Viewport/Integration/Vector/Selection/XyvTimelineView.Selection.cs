namespace XuanYu.Editor.UI;

internal sealed partial class XyvTimelineView
{
    private bool _namesOnly;
    public double NameWidth => Names;
    public void SetNamesOnly(bool value) { ResetGesture(); _namesOnly = value; InvalidateVisual(); }
    public void PickCurveKey(int source, double seconds, bool multi)
    {
        int row = _channels.ToList().FindIndex(c => c.SourceIndex == source);
        if (row < 0 || !TrackVisible(row)) return;
        var times = _channels[row].KeySeconds;
        int key = Enumerable.Range(0, times.Count).FirstOrDefault(i => Math.Abs(times[i] - seconds) < 1e-7, -1);
        if (key < 0) return;
        if (!multi && !_keys.Contains((row, key))) _keys.Clear();
        _nameSelection.Add(row); _selected = row;
        if (!_keys.Add((row, key)) && multi) _keys.Remove((row, key));
        RevealSelected(); NotifySelection();
    }
    public double HeaderHeight => Header;
    public double RowHeight => Lane;
    public double? SelectedRowTop
    {
        get
        {
            if (_selected < 0) return null;
            for (int i = 0; i < _rows.Count; i++)
                if (_rows[i].ChannelIndex == _selected) return Header + i * Lane;
            return null;
        }
    }
    public void RestoreHistorySelection(int primary, IEnumerable<int> sources, IReadOnlyDictionary<int, int[]> keys)
    {
        var ids = sources.ToHashSet();
        _nameSelection.Clear(); _keys.Clear(); _selected = -1;
        for (int row = 0; row < _channels.Count; row++)
        {
            var c = _channels[row];
            if (!ids.Contains(c.SourceIndex) || !TrackListed(row)) continue;
            _nameSelection.Add(row);
            if (c.SourceIndex == primary) _selected = row;
            if (TrackVisible(row) && keys.TryGetValue(c.SourceIndex, out var selected))
                foreach (int key in selected)
                    if (key >= 0 && key < c.KeySeconds.Count) _keys.Add((row, key));
        }
        if (_selected < 0) _selected = _nameSelection.FirstOrDefault(-1);
        RevealSelected(); NotifySelection();
    }
    public void SelectSources(IEnumerable<int> sources)
    {
        var ids = sources.ToHashSet();
        var rows = Enumerable.Range(0, _channels.Count).Where(i => ids.Contains(_channels[i].SourceIndex)).ToArray();
        // 外部主动选择隔离范围外的对象时退出通道隔离，原有隐藏状态仍保留。
        if (_visibility.IsSolo && rows.Any(i => !TrackListed(i))) _visibility.ToggleSolo([]);
        _nameSelection.Clear(); _keys.Clear(); _nameSelection.UnionWith(rows);
        _selected = rows.FirstOrDefault(-1); RevealSelected(); NotifySelection();
    }
}