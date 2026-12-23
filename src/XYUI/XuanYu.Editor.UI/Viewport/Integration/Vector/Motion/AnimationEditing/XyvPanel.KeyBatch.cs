using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private void CommitBatch(IReadOnlyDictionary<int, int[]> selection, double delta, Func<bool> change, double? destination = null)
    {
        if (SourceDirty) throw new InvalidDataException("请先提交或放弃源码草稿，再编辑关键帧。");
        var source = RequireChannel().SourceIndex;
        var times = _playback!.Channels.Where(c => selection.ContainsKey(c.SourceIndex))
            .ToDictionary(c => c.SourceIndex, c => selection[c.SourceIndex].Select(k => c.KeySeconds[k] + delta).ToArray());
        PauseAnimation(); if (!change()) return;
        Refresh(_document.IndexOf(_layers.SelectedId)); EnterAnimation(false);
        _animationTracks.Select(source, times);
        SeekAnimation(destination ?? times.Values.SelectMany(t => t).Min());
    }
    private void ApplyBatchValue(string value)
    {
        var selection = _animationTracks.Selection;
        if (selection.Count == 0) throw new InvalidDataException("请先选择关键帧。");
        var channels = _playback!.Channels.Where(c => selection.ContainsKey(c.SourceIndex)).ToArray();
        if (channels.Select(c => c.Attribute).Distinct().Count() != 1 ||
            channels.Any(c => c.Attribute == "transform") && channels.Length > 1)
            throw new InvalidDataException("批量数值修改仅支持同属性通道；不同属性可统一移动时间。");
        CommitBatch(selection, 0, () => _document.SetAnimationKeyValues(selection, value));
    }
}