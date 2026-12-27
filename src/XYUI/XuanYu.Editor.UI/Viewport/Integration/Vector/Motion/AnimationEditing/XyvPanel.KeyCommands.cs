using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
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
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs, VerticalAlignment = VerticalAlignment.Center };
        bar.Children.Add(KeyTool(EditorIconPaths.KeyInsert, "插入关键帧 I", InsertKey));
        bar.Children.Add(KeyTool(EditorIconPaths.KeyDelete, "删除关键帧 Delete", DeleteKeys));
        bar.Children.Add(KeyTool(EditorIconPaths.KeyCopy, "复制关键帧 Ctrl+C", CopyKeys));
        bar.Children.Add(KeyTool(EditorIconPaths.KeyPaste, "粘贴关键帧 Ctrl+V", PasteKeys));
        return bar;
    }
    private Button KeyTool(string path, string tip, Action action)
    {
        var b = new Button(); if (path is EditorIconPaths.KeyInsert or EditorIconPaths.KeyDelete or EditorIconPaths.KeyCopy or EditorIconPaths.KeyPaste) EditorTimelineChrome.StrokeIcon(b, tip, path);
        else SetTransportIcon(b, path, tip);
        b.Click += (_, _) => Run(action); return b;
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
        if (ShortcutBlocked(e)) return;
        if ((e.Key is Key.Left or Key.Right) && (e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift))
        {
            e.Handled = true; Run(() => StepPlayhead(e.Key == Key.Right ? 1 : -1, e.KeyModifiers == KeyModifiers.Shift)); return;
        }
        Action? action = null;
        if (MatchesShortcut("xyv.showChannels", e)) action = _animationTracks.RestoreAllChannels;
        else if (MatchesShortcut("edit.undo", e)) action = () => RunHistory(false);
        else if (IsRedoShortcut(e)) action = () => RunHistory(true);
        else if (MatchesShortcut("edit.copy", e)) action = CopyKeys;
        else if (MatchesShortcut("edit.paste", e)) action = PasteKeys;
        else if (MatchesShortcut("xyv.insertKey", e)) action = InsertKey;
        else if (MatchesShortcut("edit.delete", e)) action = DeleteKeys;
        else if (MatchesShortcut("edit.selectAll", e) || e.Key == Key.A && e.KeyModifiers == KeyModifiers.None) action = _animationTracks.SelectAllKeys;
        else if (MatchesShortcut("xyv.solo", e)) action = _animationTracks.ToggleChannelSolo;
        else if (MatchesShortcut("xyv.hideChannel", e)) action = () => _animationTracks.SetSelectedVisible(false);
        else if (MatchesShortcut("view.focus", e) || MatchesShortcut("view.fit", e)) action = FitAnimationWorkspace;
        else if (MatchesShortcut("xyv.play", e)) action = () => { if (_animationTimer.IsEnabled) PauseAnimation(); else StartAnimation(); };
        else if (e.Key == Key.Up && e.KeyModifiers == KeyModifiers.None) action = () => JumpKey(false);
        else if (e.Key == Key.Down && e.KeyModifiers == KeyModifiers.None) action = () => JumpKey(true);
        if (action is null) return; e.Handled = true; Run(action);
    }
}