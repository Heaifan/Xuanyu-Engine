using Avalonia.Controls;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private void OpenKeyMenu(Control anchor) => Run(() =>
    {
        PauseAnimation();
        var channel = _animationTracks.SelectedChannel;
        bool selected = channel is not null, single = _animationTracks.SelectedSources.Length == 1;
        bool keys = _animationTracks.SelectionCount > 0;
        bool editable = selected && !SourceDirty;
        bool structural = editable && single && channel!.Interpolation is not ("paced" or "spline") && channel!.KeySeconds.Count >= 2;
        var menu = LeftMenuStyle.Create();
        MenuItem Item(string label, Action action, bool enabled = true)
        {
            var item = new MenuItem { Header = label, IsEnabled = enabled };
            item.Click += (_, _) => Run(action); return item;
        }
        void Add(string label, Action action, bool enabled = true) => menu.Items.Add(Item(label, action, enabled));
        bool insertable = editable && single && channel is { } candidate && candidate.Interpolation != "paced" && candidate.KeySeconds.Count >= 2 &&
            _animationPosition > candidate.Begin && _animationPosition < Math.Min(candidate.End, candidate.CycleEnd) &&
            !candidate.KeySeconds.Any(t => Math.Abs(t - _animationPosition) < 1e-9 * (candidate.CycleEnd - candidate.Begin));
        Add("添加关键帧（I）", InsertKey, insertable);
        Add("删除关键帧（Delete）", DeleteKeys, editable && keys && _playback is { } playback && _animationTracks.Selection.Keys.All(source =>
            playback.Channels.Any(c => c.SourceIndex == source && c.Interpolation is not ("paced" or "spline") && c.KeySeconds.Count >= 2)));
        Add("复制关键帧（Ctrl+C）", CopyKeys, selected && keys && _animationTracks.Selection.Count == 1);
        Add("粘贴关键帧（Ctrl+V）", PasteKeys, structural && _copiedKeys is { } copy && copy.Attribute == channel!.Attribute);
        menu.Items.Add(new Separator());
        var mode = new MenuItem { Header = "转换通道插值", IsEnabled = editable && single && channel!.Interpolation != "paced" && channel!.Attribute != "visibility" && channel!.KeySeconds.Count >= 2 };
        foreach (var (name, value) in new[] { ("贝塞尔", "spline"), ("线性", "linear"), ("阶跃", "discrete") })
            mode.Items.Add(Item(name, () => CommitInterpolation(channel!.SourceIndex, () => _document.SetAnimationInterpolation(channel!.SourceIndex, value)), channel?.Interpolation != value));
        menu.Items.Add(mode); menu.Items.Add(new Separator());
        Add("显示选中通道", () => _animationTracks.SetSelectedVisible(true), selected);
        Add("隐藏选中通道（H）", () => _animationTracks.SetSelectedVisible(false), selected);
        Add("显示全部通道（Alt+H）", _animationTracks.RestoreAllChannels);
        Add("隔离通道 / 恢复", _animationTracks.ToggleChannelSolo, selected);
        Add("适合当前视图（Home）", FitAnimationWorkspace);
        menu.Open(anchor);
    });
}