using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Right;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly List<(XyvTimelineChannel Channel, TextBox Value, Button Diamond)> _propertyRows = [];
    private void ShowAnimationChannel(XyvTimelineChannel? channel, int key = -1)
    {
        _propertyRows.Clear();
        _curveView.SetSplineTarget(-1, -1, null);
        if (channel is null) { _animationChannelInfo.Content = Hint("展开对象，选择动画属性或关键帧"); return; }
        var info = _document.Animations[channel.SourceIndex];
        var tree = _document.Tree;
        var item = info.TargetLayerId is { } id ? tree.FirstOrDefault(x => x.Id == id) : null;
        var body = new StackPanel { Spacing = EditorSpacing.Xs };
        body.Children.Add(AnimationObjectCard(item, channel));
        var channels = _playback!.Channels.Where(c => _document.Animations[c.SourceIndex].TargetPath == info.TargetPath);
        foreach (var set in channels.GroupBy(PropertyCategory).OrderBy(g => g.Key))
        {
            var group = Group(set.Key switch { 0 => "变换", 1 => "外观", _ => "几何" });
            var form = RightRepresentationEditor.FormBody();
            foreach (var c in set) form.Children.Add(AnimationPropertyRow(c));
            group.AddControl(form); body.Children.Add(group);
        }
        var timing = Group("动画属性"); var details = RightRepresentationEditor.FormBody();
        void Row(string name, string value)
        {
            var text = new TextBox { Text = value, IsReadOnly = true };
            ToolTip.SetTip(text, value); details.Children.Add(RightRepresentationEditor.Field(name, text));
        }
        Row("通道", $"{channel.SourceIndex + 1:D2} · {PropertyName(channel)}"); Row("插值", channel.Interpolation);
        Row("区间", $"{channel.Begin:0.###} — {channel.End:0.###} s");
        if (key >= 0) Row("关键帧", $"{channel.KeySeconds[key]:0.###} s");
        if (_animationTracks.SelectionCount > 1) Row("已选", $"{_animationTracks.SelectionCount} 帧 / {_animationTracks.Selection.Count} 通道");
        timing.AddControl(details); body.Children.Add(timing);
        body.Children.Add(BuildInterpolationInspector(channel, key));
        _animationChannelInfo.Content = body; UpdateAnimationProperties();
    }
    private Control AnimationObjectCard(XyvTreeItem? item, XyvTimelineChannel channel)
    {
        var card = new Grid { ColumnDefinitions = new("46,*"), ColumnSpacing = EditorSpacing.Md };
        Control preview = new XyvThumbnail(item is null ? null : _document.Visual as XyvNativeScene, item?.Index ?? -1, item?.Kind ?? channel.Attribute,
            resource: item is null ? XyvResourcePreview.Gradient(XElement.Parse(_document.Svg), _document.Animations[channel.SourceIndex]) : null) { Width = 40, Height = 40 };
        Place(card, new Border { Child = preview, Width = 46, Height = 46, Background = EditorTheme.PanelBg, CornerRadius = new CornerRadius(4) }, 0);
        var title = new TextBlock { Text = item?.Label ?? channel.Target, FontSize = 13, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
        var subtitle = new TextBlock { Text = $"{item?.Kind ?? channel.Attribute} · 动画对象", FontSize = 11, Foreground = EditorTheme.TextSub };
        ToolTip.SetTip(title, title.Text);
        Place(card, new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = EditorSpacing.Xs, Children = { title, subtitle } }, 0, 1);
        return new Border { Child = card, Margin = new Thickness(EditorSpacing.Md, EditorSpacing.Sm, EditorSpacing.Md, EditorSpacing.Micro), Padding = new Thickness(EditorSpacing.Md),
            CornerRadius = new CornerRadius(5), Background = EditorTheme.PanelHeaderBg, BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1) };
    }
    private static int PropertyCategory(XyvTimelineChannel c) => c.Attribute switch
    {
        "transform" => 0,
        "fill" or "stroke" or "opacity" or "fill-opacity" or "stroke-opacity" or "stroke-width" or "stroke-dashoffset" or "stop-color" or "stop-opacity" => 1,
        _ => 2
    };
    private string PropertyName(XyvTimelineChannel c) => XyvAnimationPropertyLabel.Format(
        _document.Animations[c.SourceIndex].Attributes.GetValueOrDefault("type", c.Attribute));
}