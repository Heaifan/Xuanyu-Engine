using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.UI.Right;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly TextBox _keyTime = KeyInput("时间 / 秒"), _keyValue = KeyInput("原生值");
    private TextBlock _keyTimeLabel = null!;
    private readonly StackPanel _keyFields = new();
    private RightPropertyGroup? _keyGroup;
    private Control BuildKeyInspector()
    {
        var group = Group("关键帧编辑"); _keyGroup = group;
        _keyFields.Margin = new Thickness(8, 3); _keyFields.Spacing = 2;
        var time = KeyRow("时间（秒）", _keyTime, ApplyKeyTime);
        _keyTimeLabel = (TextBlock)time.Children[0]; _keyFields.Children.Add(time);
        _keyFields.Children.Add(KeyRow("数值", _keyValue, () => ApplyBatchValue(_keyValue.Text ?? "")));
        group.AddControl(_keyFields); ClearKeyInspector(); return group;
    }
    private static TextBox KeyInput(string placeholder) => new() { PlaceholderText = placeholder };
    private Grid KeyRow(string label, TextBox input, Action action)
    {
        var row = RightRepresentationEditor.Field(label, input);
        row.ColumnDefinitions = new("74,*,26");
        var apply = KeyTool("M3 8 L7 12 14 4 12 3 7 9 4 6 Z", "应用", action);
        apply.Width = 24; apply.Height = 24; Place(row, apply, 0, 2);
        input.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; Run(action); } };
        return row;
    }
    private void ShowAnimationChannel(XyvTimelineChannel? channel, int key = -1)
    {
        if (channel is null) { _animationChannelInfo.Content = Hint("请选择动画通道或关键帧"); return; }
        var form = RightRepresentationEditor.FormBody();
        void Row(string name, string value)
        {
            var field = new TextBlock { Text = value, FontSize = 11, Foreground = EditorTheme.TextMain,
                TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis };
            ToolTip.SetTip(field, value); form.Children.Add(RightRepresentationEditor.Field(name, field));
        }
        Row("目标", channel.Target); Row("属性", channel.Attribute);
        Row("插值", channel.Interpolation.ToString()); Row("区间", $"{channel.Begin:0.###} — {channel.End:0.###} s");
        if (key >= 0) { Row("关键帧", $"{channel.KeySeconds[key]:0.###} s"); Row("数值", channel.KeyValues[key]); }
        if (_animationTracks.SelectionCount > 1) Row("已选", $"{_animationTracks.SelectionCount} 帧 / {_animationTracks.Selection.Count} 通道");
        _animationChannelInfo.Content = form;
    }
    private void ApplyKeyTime()
    {
        if (!double.TryParse(_keyTime.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double t) || !double.IsFinite(t))
            throw new InvalidDataException("请输入有限时间（秒）。");
        if (_animationTracks.SelectionCount > 1) MoveKeys(t);
        else MoveKeys(t - RequireChannel().KeySeconds[_animationTracks.SelectedKeys.Single()]);
    }
    private void ClearKeyInspector()
    { _keyTime.Text = _keyValue.Text = ""; _keyFields.IsVisible = false; if (_keyGroup is not null) _keyGroup.IsVisible = false; }
    private void UpdateKeyInspector(XyvTimelineChannel channel, int key)
    {
        ClearKeyInspector(); int count = _animationTracks.SelectionCount;
        if (count == 0) return;
        _keyFields.IsVisible = true; if (_keyGroup is not null) _keyGroup.IsVisible = true;
        _keyTimeLabel.Text = count > 1 ? "偏移（秒）" : "时间（秒）";
        _keyTime.Text = count > 1 ? "0" : channel.KeySeconds[key].ToString("G17", CultureInfo.InvariantCulture);
        _keyValue.Text = count == 1 ? channel.KeyValues[key] : "";
        var selection = _animationTracks.Selection;
        var channels = _playback!.Channels.Where(c => selection.ContainsKey(c.SourceIndex)).ToArray();
        _keyFields.Children[1].IsVisible = channels.Select(c => c.Attribute).Distinct().Count() == 1 &&
            (channels.Length == 1 || channels[0].Attribute != "transform");
    }
    private void SelectAnimationSource(int index, int key)
    {
        var channel = _playback!.Channels.Single(c => c.SourceIndex == index);
        ShowAnimationChannel(channel, key);
        UpdateKeyInspector(channel, key);
        if (SourceDirty || !_sourceOpen) return;
        var root = XDocument.Parse(_committedSource, LoadOptions.SetLineInfo);
        XNamespace ns = "http://www.w3.org/2000/svg";
        var nodes = root.Descendants().Where(e => e.Name.Namespace == ns &&
            e.Name.LocalName is "animate" or "animateTransform" or "animateMotion" or "animateColor" or "set").ToArray();
        if (index >= nodes.Length) return;
        int line = ((IXmlLineInfo)nodes[index]).LineNumber;
        if (!_editingSource) { HighlightSource(line - 1); return; }
        string text = _source.Text ?? ""; int start = 0;
        for (int i = 1; i < line; i++) start = text.IndexOf('\n', start) + 1;
        int end = text.IndexOf('\n', start); if (end < 0) end = text.Length;
        _source.CaretIndex = start; _source.SelectionStart = start; _source.SelectionEnd = end;
        _sourcePosition.Text = $"行 {line} · 动画声明 · SVG";
    }

}