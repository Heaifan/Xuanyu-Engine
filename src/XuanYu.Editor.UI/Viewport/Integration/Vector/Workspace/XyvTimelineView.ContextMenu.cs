using Avalonia;
using Avalonia.Controls;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvTimelineView
{
    public event Action<Control>? MenuRequested;
    private void RequestKeyMenu(Point p)
    {
        if (_dragging || _scrubbing || _boxing) return;
        Focus();
        int visible = (int)Math.Floor((p.Y - Header) / Lane);
        if (p.Y >= HeaderBottom && visible >= 0 && visible < _rows.Count)
        {
            var item = _rows[visible];
            if (item.IsGroup) SelectNames(item.Channels, false);
            else
            {
                int row = item.ChannelIndex;
                var channel = _channels[row];
                int hit = !_namesOnly && p.X >= Names && TrackVisible(row)
                    ? Enumerable.Range(0, channel.KeySeconds.Count).Where(k => Math.Abs(X(channel.KeySeconds[k]) - p.X) <= KeyHitRadius)
                        .OrderBy(k => Math.Abs(X(channel.KeySeconds[k]) - p.X)).FirstOrDefault(-1) : -1;
                if (hit >= 0) { PickCurveKey(channel.SourceIndex, channel.KeySeconds[hit], false); Seek?.Invoke(channel.KeySeconds[hit]); }
                else if (!SelectedSources.Contains(channel.SourceIndex)) SelectName(row, false);
                else if (_selected != row) { _selected = row; NotifySelection(); }
                if (hit >= 0) { MenuRequested?.Invoke(this); return; }
            }
        }
        if (!_namesOnly && p.X >= Names) Seek?.Invoke(Math.Clamp(SnapTime(Time(p.X), SnapSeconds), 0, _duration));
        MenuRequested?.Invoke(this);
    }
}