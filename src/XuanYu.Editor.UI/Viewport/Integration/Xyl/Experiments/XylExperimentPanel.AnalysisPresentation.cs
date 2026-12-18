using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private static WrapPanel AnalysisLine() => new() { Orientation = Orientation.Horizontal,
        Margin = new Thickness(5, 1) };

    private static TextBlock AnalysisLabel(string text) => new() { Text = text, FontSize = 13,
        Foreground = EditorTheme.TextMain, Margin = new Thickness(5, 3),
        VerticalAlignment = VerticalAlignment.Center };

    private static Button AnalysisButton(string text, bool selected, Action action)
    {
        var button = ButtonFor(text, action); button.Margin = new Thickness(2);
        button.Padding = new Thickness(9, 3); button.MinHeight = 28;
        if (selected) { button.Background = XylExperimentPalette.Experiment.Header;
            button.Foreground = XylExperimentPalette.Experiment.Accent;
            button.BorderBrush = XylExperimentPalette.Experiment.Accent; }
        return button;
    }

    private string AnalysisGroupName(int caseIndex, Guid? objectId)
    {
        var state = _session.ResultState!;
        string obj = state.Objects.FirstOrDefault(o => o.Object.Id == objectId)?.Object.Name ?? "无对象";
        // Matrix 按对象外层、模型内层排列；用运行时快照而非当前材料命名。
        return $"#{caseIndex + 1} · {obj} / {AnalysisModelName(caseIndex)}";
    }

    private string AnalysisModelName(int caseIndex) =>
        _session.ResultState!.Models[caseIndex % _session.ResultState!.Models.Length].Name;

    private string AnalysisOutputName(int caseIndex, string name)
    {
        var models = _session.ResultState!.Models;
        foreach (var port in models[caseIndex % models.Length].Model.OutputPorts)
            if (port.Name == name && !string.IsNullOrWhiteSpace(port.Unit)) return $"{name} ({port.Unit})";
        return name;
    }

    private static string AnalysisNumber(double value) => value.ToString("G6");
}