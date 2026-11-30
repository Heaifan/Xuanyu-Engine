using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private (string Attribute, double[] Offsets, string[] Values)? _copiedKeys;
    private XyvTimelineChannel RequireChannel() => _animationTracks.SelectedChannel ?? throw new InvalidDataException("请先选择动画通道。");
    private Control BuildKeyTools()
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
        bar.Children.Add(KeyTool("M7 2 H9 V7 H14 V9 H9 V14 H7 V9 H2 V7 H7 Z", "插入关键帧 I", InsertKey));
        bar.Children.Add(KeyTool("M3 7 H13 V9 H3 Z", "删除关键帧 Delete", DeleteKeys));
        bar.Children.Add(KeyTool("M2 2 H10 V4 H4 V10 H2 Z M6 6 H14 V14 H6 Z", "复制关键帧 Ctrl+C", CopyKeys));
        bar.Children.Add(KeyTool("M3 3 H6 V1 H10 V3 H13 V15 H3 Z M5 6 V13 H11 V6 Z", "粘贴关键帧 Ctrl+V", PasteKeys));
        bar.Children.Add(_animationTime); return bar;
    }
    private Button KeyTool(string path, string tip, Action action)
    {
        var b = new Button(); SetTransportIcon(b, path, tip); b.Click += (_, _) => Run(action); return b;
    }
    private void CommitKeyEdit(int source, double[] selection, Func<bool> change)
    {
        if (SourceDirty) throw new InvalidDataException("请先提交或放弃源码草稿，再编辑关键帧。");
        PauseAnimation();
        if (!change()) return;
        Refresh(_document.IndexOf(_layers.SelectedId)); EnterAnimation(false);
        _animationTracks.Select(source, selection);
        if (selection.Length > 0) SeekAnimation(selection[0]);
    }
    private void MoveKeys(double delta, double? destination = null)
    {
        var selection = _animationTracks.Selection; if (selection.Count == 0 || delta == 0) return;
        CommitBatch(selection, delta, () => _document.MoveAnimationKeys(selection, delta), destination);
    }
    private void InsertKey()
    {
        if (_animationTracks.SelectedSources.Length != 1) throw new InvalidDataException("插入请选择单个通道。");
        var c = RequireChannel(); double t = _animationPosition;
        void Insert() => CommitKeyEdit(c.SourceIndex, [t], () => _document.InsertAnimationKey(c.SourceIndex, t));
        if (_curveMode) _curveView.KeepView(Insert); else Insert();
    }
    private void DeleteKeys()
    {
        var selection = _animationTracks.Selection; if (selection.Count == 0) return;
        CommitKeyEdit(RequireChannel().SourceIndex, [], () => _document.DeleteAnimationKeys(selection));
    }
    private void CopyKeys()
    {
        var c = RequireChannel(); var keys = _animationTracks.SelectedKeys;
        if (_animationTracks.Selection.Count > 1) throw new InvalidDataException("复制暂仅支持单通道；跨通道可统一移动或删除。");
        if (keys.Length == 0) return;
        _copiedKeys = (c.Attribute, keys.Select(k => c.KeySeconds[k] - c.KeySeconds[keys[0]]).ToArray(), keys.Select(k => c.KeyValues[k]).ToArray());
        _status.Text = $"XYV · 已复制 {keys.Length} 个关键帧";
    }
    private void PasteKeys()
    {
        if (_animationTracks.Selection.Count > 1) throw new InvalidDataException("粘贴请选择单个通道。");
        var c = RequireChannel(); if (_copiedKeys is not { } copy || copy.Attribute != c.Attribute)
            throw new InvalidDataException("请选择与复制内容相同属性的通道。");
        var times = copy.Offsets.Select(t => t + _animationPosition).ToArray();
        CommitKeyEdit(c.SourceIndex, times, () => _document.PasteAnimationKeys(c.SourceIndex, times, copy.Values));
    }
    private void JumpKey(bool next)
    {
        if (_playback is not { } p) return;
        var times = p.Channels.SelectMany(c => c.KeySeconds).Distinct().Order().ToArray();
        double t = next ? times.FirstOrDefault(t => t > _animationPosition + 1e-7, _animationPosition) :
            times.LastOrDefault(t => t < _animationPosition - 1e-7, _animationPosition);
        PauseAnimation(); SeekAnimation(t);
    }
    private void OnTimelineKey(KeyEventArgs e)
    {
        if ((e.Key is Key.Left or Key.Right) && (e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift))
        {
            e.Handled = true; Run(() => StepPlayhead(e.Key == Key.Right ? 1 : -1, e.KeyModifiers == KeyModifiers.Shift)); return;
        }
        if (e.Key == Key.H && e.KeyModifiers == KeyModifiers.Alt)
        { e.Handled = true; Run(_animationTracks.RestoreAllChannels); return; }
        if (e.Key == Key.Z && e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Shift))
        { e.Handled = true; RunHistory(true); return; }
        Action? action = e.KeyModifiers == KeyModifiers.Control ? e.Key switch
        { Key.C => CopyKeys, Key.V => PasteKeys, Key.Z => () => RunHistory(false), Key.Y => () => RunHistory(true), _ => null } :
            e.KeyModifiers == KeyModifiers.None ? e.Key switch
            { Key.I => InsertKey, Key.Delete => DeleteKeys, Key.A => _animationTracks.SelectAllKeys,
                Key.Divide => _animationTracks.ToggleChannelSolo, Key.H => () => _animationTracks.SetSelectedVisible(false),
                Key.F or Key.Home => FitAnimationWorkspace,
                Key.Space => () => { if (_animationTimer.IsEnabled) PauseAnimation(); else StartAnimation(); },
                Key.Up => () => JumpKey(false), Key.Down => () => JumpKey(true), _ => null } : null;
        if (action is null) return; e.Handled = true; Run(action);
    }
}