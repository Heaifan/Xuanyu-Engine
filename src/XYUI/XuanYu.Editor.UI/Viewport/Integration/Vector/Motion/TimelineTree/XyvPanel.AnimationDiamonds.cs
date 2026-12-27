using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using XuanYu.Editor.UI.Right;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private Grid AnimationPropertyRow(XyvTimelineChannel channel)
    {
        var value = new TextBox { IsReadOnly = true };
        ToolTip.SetTip(value, "当前原生值；暂停并定位至关键帧后可直接修改，Enter 提交");
        value.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter || value.IsReadOnly) return;
            e.Handled = true; string raw = value.Text ?? "";
            Run(() => ApplyPropertyValue(channel, raw));
        };
        string name = $"{channel.SourceIndex + 1:D2} · {PropertyName(channel)}";
        var row = RightRepresentationEditor.Field(name, value);
        foreach (var label in row.Children.OfType<TextBlock>())
        { label.TextWrapping = TextWrapping.Wrap; label.TextTrimming = TextTrimming.None; ToolTip.SetTip(label, name); }
        row.ColumnDefinitions = new("74,*,26");
        var button = KeyTool("M8 2 L14 8 8 14 2 8 Z M8 4 L4 8 8 12 12 8 Z", "选择当前关键帧，或在当前时刻插帧", () => PropertyKey(channel));
        button.Width = 24; button.Height = 24; button.MinWidth = 0; button.MinHeight = 0;
        button.Padding = new Thickness(EditorSpacing.Micro); Place(row, button, 0, 2);
        _propertyRows.Add((channel, value, button)); return row;
    }
    private static int KeyAt(XyvTimelineChannel c, double time)
    {
        for (int i = 0; i < c.KeySeconds.Count; i++)
            if (Math.Abs(c.KeySeconds[i] - time) < 1e-7) return i;
        return -1;
    }
    private void UpdateAnimationProperties()
    {
        foreach (var (c, value, diamond) in _propertyRows)
        {
            int key = KeyAt(c, _animationPosition);
            string text = key >= 0 ? c.KeyValues[key] : _playback!.SampleChannel(c.SourceIndex, _animationPosition) ?? "—";
            if (value.Text != text) value.Text = text;
            value.IsReadOnly = key < 0 || _animationTimer.IsEnabled;
            if (diamond.Content is PathIcon icon)
            {
                bool hasKey = key >= 0;
                if (icon.Tag is not bool previous || previous != hasKey)
                {
                    icon.Data = EditorSvgGeometry.Parse(hasKey ? "M8 2 L14 8 8 14 2 8 Z" : "M8 2 L14 8 8 14 2 8 Z M8 4 L4 8 8 12 12 8 Z");
                    icon.Tag = hasKey;
                }
                icon.Foreground = hasKey ? EditorTheme.Accent : EditorTheme.TextSub;
            }
        }
    }
    private void ApplyPropertyValue(XyvTimelineChannel c, string raw)
    {
        int key = KeyAt(c, _animationPosition);
        if (key < 0) return;
        CommitKeyEdit(c.SourceIndex, [c.KeySeconds[key]], () => _document.SetAnimationKeyValue(c.SourceIndex, key, raw));
    }
    private void PropertyKey(XyvTimelineChannel c)
    {
        PauseAnimation(); double time = _animationPosition;
        int key = KeyAt(c, time);
        if (key >= 0) { _animationTracks.Select(c.SourceIndex, [c.KeySeconds[key]]); SeekAnimation(c.KeySeconds[key]); return; }
        CommitKeyEdit(c.SourceIndex, [time], () => _document.InsertAnimationKey(c.SourceIndex, time));
    }
}