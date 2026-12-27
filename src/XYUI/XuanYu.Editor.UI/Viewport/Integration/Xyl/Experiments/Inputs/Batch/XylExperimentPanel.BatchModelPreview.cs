using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private Control BuildBatchModelPreview(XylExperimentModelEntry item)
    {
        var body = new StackPanel { Spacing = EditorSpacing.Md, Children = { BatchHeading("模型"), Label("模型名称：" + item.Name),
            FormulaPreview(item), Label("输入：" + string.Join("、", item.Model.Parameters.Select(p => p.Name))),
            Label("输出：" + string.Join("、", item.Model.OutputPorts.Select(p => p.Name))), BatchHeading("结果 · 上次运行") } };
        if (_session.Result is not { } result || _session.ResultState is not { } state)
        { body.Children.Add(Label("尚未运行实验。应用设置后点击运行。")); return body; }
        int index = Array.FindIndex(state.Models, m => m.InstanceId == item.InstanceId);
        if (index < 0) { body.Children.Add(Label("当前模型尚无历史样本。")); return body; }
        var model = state.Models[index].Model;
        var inputs = model.Parameters.Select(p => p.Name).ToArray();
        var outputs = model.OutputPorts.Select(p => p.Name).ToArray();
        var samples = result.Samples.Where(s => s.CaseIndex % state.Models.Length == index).Take(5).ToArray();
        if (samples.Length == 0) { body.Children.Add(Label("当前模型尚无历史样本。")); return body; }
        body.Children.Add(Label("仅展示已有样本，非当前草稿计算结果。"));
        var rows = new StackPanel();
        rows.Children.Add(BatchPreviewRow(["对象", ..inputs, ..outputs], true));
        foreach (var sample in samples)
        {
            string name = state.Objects.FirstOrDefault(o => o.Object.Id == sample.ObjectId)?.Object.Name ?? "无对象";
            rows.Children.Add(BatchPreviewRow([name, ..inputs.Select(n => ReadValue(sample.Inputs, n)),
                ..outputs.Select(n => ReadValue(sample.Outputs, n))], false));
        }
        body.Children.Add(new ScrollViewer { Content = rows, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled });
        return body;
    }

    private static Control BatchPreviewRow(string[] values, bool header)
    {
        var row = new Grid { ColumnDefinitions = new(string.Join(",", values.Select((_, i) => i == 0 ? "64" : "46"))) };
        for (int i = 0; i < values.Length; i++)
        {
            var label = Label(values[i]); label.TextWrapping = TextWrapping.NoWrap; label.TextTrimming = TextTrimming.CharacterEllipsis;
            ToolTip.SetTip(label, values[i]);
            Place(row, new Border { Padding = new Thickness(EditorSpacing.Xs), BorderBrush = XylExperimentPalette.GridLine,
                BorderThickness = new Thickness(0, 0, 1, 1), Background = header ? XylExperimentPalette.Experiment.Header : EditorTheme.PanelBg,
                Child = label }, 0, i);
        }
        return row;
    }
}