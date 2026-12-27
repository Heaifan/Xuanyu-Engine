using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    internal TextBlock OperationNotice { get; } = new()
    {
        Text = "实验操作 · 等待导入对象或模型", FontSize = 11,
        Foreground = EditorTheme.TextSub, VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(EditorSpacing.Md, 0), TextTrimming = TextTrimming.CharacterEllipsis,
        HorizontalAlignment = HorizontalAlignment.Stretch
    };

    private void SetOperationNotice(string message, bool error = false, bool neutral = false)
    {
        OperationNotice.Text = "实验操作 · " + message;
        OperationNotice.Foreground = error ? XylExperimentPalette.Error : neutral ? EditorTheme.TextSub : XylExperimentPalette.Experiment.Accent;
        ToolTip.SetTip(OperationNotice, OperationNotice.Text);
    }
}