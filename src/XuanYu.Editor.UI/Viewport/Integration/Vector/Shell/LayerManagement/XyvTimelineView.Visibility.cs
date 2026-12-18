using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvTimelineView
{
    private readonly XyvChannelVisibility _visibility = new();
    private readonly HashSet<int> _nameSelection = [];
    private string[] _channelIds = [];
    private const double EyeWidth = 22;
    public int[] SelectedSources => new[] { _selected }.Concat(_nameSelection).Concat(_keys.Select(k => k.Row))
        .Where(i => i >= 0).Distinct().Select(i => _channels[i].SourceIndex).ToArray();
    public bool IsChannelSolo => _visibility.IsSolo;
    public bool SourceVisible(int source)
    {
        int row = _channels.ToList().FindIndex(c => c.SourceIndex == source);
        return row >= 0 && TrackVisible(row);
    }
    public bool SourceListed(int source) => Enumerable.Range(0, _channels.Count).Any(i => _channels[i].SourceIndex == source && TrackListed(i));
    private bool TrackVisible(int row) => _visibility.IsVisible(_channelIds[row]);
    private bool TrackListed(int row) => _visibility.IsListed(_channelIds[row]);
    private void BindVisibility(XyvDocument doc, bool reset)
    {
        var ids = doc.Animations.Select(a => a.Attributes.GetValueOrDefault("id") is { Length: > 0 } id ? "id:" + id : a.SourceXml).ToArray();
        var counts = ids.GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
        _channelIds = _channels.Select(c => counts[ids[c.SourceIndex]] == 1 ? ids[c.SourceIndex] : Guid.NewGuid().ToString()).ToArray();
        _nameSelection.Clear(); _visibility.Rebind(_channelIds, reset);
    }
    public void ToggleChannelSolo()
    {
        var selected = SelectedSources.ToHashSet();
        _visibility.ToggleSolo(Enumerable.Range(0, _channels.Count).Where(i => selected.Contains(_channels[i].SourceIndex)).Select(i => _channelIds[i]));
        if (_visibility.IsSolo)
        {
            _nameSelection.RemoveWhere(i => !TrackListed(i)); _keys.RemoveWhere(k => !TrackListed(k.Row));
            if (_selected < 0 || !TrackVisible(_selected)) _selected = Enumerable.Range(0, _channels.Count).FirstOrDefault(TrackVisible, -1);
        }
        RebuildRows(); NotifySelection();
    }
    private void ToggleRowVisibility(XyvTimelineRow row)
    {
        _visibility.Toggle(row.Channels.Where(TrackListed).Select(i => _channelIds[i]));
        _keys.RemoveWhere(k => !TrackVisible(k.Row));
        RebuildRows(); NotifySelection();
    }
    public void SetSelectedVisible(bool visible)
    {
        var sources = SelectedSources.ToHashSet();
        _visibility.SetVisible(Enumerable.Range(0, _channels.Count).Where(i => sources.Contains(_channels[i].SourceIndex)).Select(i => _channelIds[i]), visible);
        _keys.RemoveWhere(k => !TrackVisible(k.Row)); RebuildRows(); NotifySelection();
    }
    public void RestoreAllChannels() { _visibility.RestoreAll(); RebuildRows(); NotifySelection(); }
    private void SelectName(int row, bool multi) => SelectNames([row], multi);
    private void SelectNames(IEnumerable<int> rows, bool multi)
    {
        var items = rows.Where(TrackListed).ToArray();
        if (!multi) { _nameSelection.Clear(); _keys.Clear(); }
        if (multi && items.All(_nameSelection.Contains))
        { _nameSelection.ExceptWith(items); _keys.RemoveWhere(k => items.Contains(k.Row)); }
        else _nameSelection.UnionWith(items);
        _selected = items.FirstOrDefault(_nameSelection.Contains, _nameSelection.FirstOrDefault(-1));
        RevealSelected(); NotifySelection();
    }
    private void DrawEye(DrawingContext c, XyvTimelineRow row, double y)
    {
        bool shown = row.Channels.Any(TrackVisible);
        double x = Names - EyeWidth / 2 - 3, middle = y + Lane / 2;
        var pen = new Pen(shown ? EditorTheme.TextMain : EditorTheme.TextSub, 1.2);
        c.DrawEllipse(null, pen, new Rect(x - 7, middle - 4, 14, 8));
        c.DrawEllipse(shown ? EditorTheme.TextMain : null, pen, new Rect(x - 2, middle - 2, 4, 4));
        if (!shown) c.DrawLine(pen, new Point(x - 7, middle - 6), new Point(x + 7, middle + 6));
    }
}