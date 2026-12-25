using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.UI.Right;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly record struct ChannelOption(string Property, string From, string To)
    { public override string ToString() => XyvAnimationPropertyLabel.Format(Property); }
    private Control BuildChannelAuthoring()
    {
        ChannelOption[] options =
        [
            new("opacity", "1", "0"), new("translate", "0 0", "50 0"),
            new("rotate", "0", "90"), new("scale", "1 1", "2 2"),
            new("fill", "#ffffff", "#ff0000"), new("stroke", "#000000", "#ff0000"),
            new("fill-opacity", "1", "0"), new("stroke-opacity", "1", "0"),
            new("stroke-width", "1", "3"), new("stroke-dashoffset", "0", "10"),
            new("visibility", "visible", "hidden"), new("d", "", ""),
            .. new[] { "x", "y", "cx", "cy", "r", "rx", "ry", "width", "height", "x1", "y1", "x2", "y2" }
                .Select(p => new ChannelOption(p, "10", "30"))
        ];
        var property = new ComboBox { ItemsSource = options, SelectedIndex = 0 };
        EditorSelectionStyles.ApplyCombo(property);
        var from = new TextBox { Text = options[0].From }; var to = new TextBox { Text = options[0].To };
        var begin = new TextBox { Text = "0" }; var duration = new TextBox { Text = "2" };
        property.SelectionChanged += (_, _) =>
        { if (property.SelectedItem is ChannelOption option) { from.Text = option.From; to.Text = option.To; } };
        var form = RightRepresentationEditor.FormBody();
        foreach (var (label, input) in new (string, Control)[]
            { ("属性", property), ("首值", from), ("末值", to), ("开始(s)", begin), ("时长(s)", duration) })
            form.Children.Add(RightRepresentationEditor.Field(label, input));
        var create = new Button { Content = "创建通道", HorizontalAlignment = HorizontalAlignment.Stretch };
        StyleButton(create);
        create.Click += (_, _) => Run(() =>
        {
            if (property.SelectedItem is not ChannelOption option) return;
            if (!double.TryParse(begin.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double start) ||
                !double.TryParse(duration.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double length))
                throw new InvalidDataException("请输入有效的开始时间和时长（秒）。");
            CreateChannel(option.Property, from.Text ?? "", to.Text ?? "", start, length);
        });
        form.Children.Add(create);
        form.Children.Add(Hint("首末值为可修改示例；变换使用 SVG 原生替换语义。"));
        var group = Group("动画通道管理");
        var delete = new Button { Content = "删除当前通道", HorizontalAlignment = HorizontalAlignment.Stretch };
        StyleButton(delete); ToolTip.SetTip(delete, "仅删除当前主通道的动画声明，不删除图层；可撤销");
        delete.Click += (_, _) => Run(DeleteChannel);
        form.Children.Add(delete);
        group.AddControl(form); group.SetExpanded(false); return group;
    }
    private void CreateChannel(string property, string from, string to, double begin, double duration)
    {
        if (SourceDirty) throw new InvalidDataException("请先保存或放弃源码草稿。");
        if (_layers.SelectedIndices.Count != 1) throw new InvalidDataException("请选择一个目标图层（可以没有动画）。");
        PauseAnimation(); int layer = _layers.SelectedIndex;
        int source = _document.AddAnimationChannel(layer, property, from, to, begin, duration);
        Refresh(layer); EnterAnimation(false);
        if (!string.IsNullOrWhiteSpace(_channelSearch.Text)) _channelSearch.Text = "";
        _animationTracks.SelectSources([source]); SeekAnimation(begin);
        _status.Text = $"XYV · 已新建 {XyvAnimationPropertyLabel.Format(property)} 通道，可撤销。";
    }
    private void DeleteChannel()
    {
        if (SourceDirty) throw new InvalidDataException("请先保存或放弃源码草稿。");
        if (_animationTracks.SelectedSources.Length != 1) throw new InvalidDataException("请只选择一个要删除的动画通道。");
        var channel = RequireChannel(); PauseAnimation();
        var layer = _layers.SelectedId;
        if (!_document.DeleteAnimationChannel(channel.SourceIndex)) return;
        Refresh(_document.IndexOf(layer)); EnterAnimation(false);
        _status.Text = "XYV · 已删除当前动画通道，可撤销。";
    }
}