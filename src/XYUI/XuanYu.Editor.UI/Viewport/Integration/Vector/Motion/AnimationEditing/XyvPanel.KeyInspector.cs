using System.Globalization;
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
        _keyFields.Margin = new Thickness(EditorSpacing.InspectorPadding, EditorSpacing.Xs); _keyFields.Spacing = EditorSpacing.InspectorRowGap;
        var time = KeyRow("时间（秒）", _keyTime, ApplyKeyTime);
        _keyTimeLabel = (TextBlock)time.Children[0]; _keyFields.Children.Add(time);
        _keyFields.Children.Add(KeyRow("数值", _keyValue, () => ApplyBatchValue(_keyValue.Text ?? "")));
        group.AddControl(_keyFields); ClearKeyInspector(); return group;
    }
    private static TextBox KeyInput(string placeholder) => new() { PlaceholderText = placeholder };
    private Grid KeyRow(string label, TextBox input, Action action)
    {
        var row = RightRepresentationEditor.Field(label, input);
        row.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(26)));
        var apply = KeyTool("M3 8 L7 12 14 4 12 3 7 9 4 6 Z", "应用", action);
        apply.Width = 24; apply.Height = 24; Place(row, apply, 0, 2);
        input.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; Run(action); } };
        return row;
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
        if (index < 0) { ShowAnimationChannel(null); ClearKeyInspector(); return; }
        var channel = _playback!.Channels.Single(c => c.SourceIndex == index);
        ShowAnimationChannel(channel, key);
        UpdateKeyInspector(channel, key);
        NavigateAnimationSource(index);
    }
}