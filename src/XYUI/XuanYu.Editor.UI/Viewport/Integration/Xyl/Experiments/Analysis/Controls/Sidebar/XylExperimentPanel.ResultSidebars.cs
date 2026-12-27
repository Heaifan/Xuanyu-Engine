using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private void ResetResultSidebars()
    {
        _analysisChartSettings.Content = null; _analysisChartSettings.IsVisible = false;
        _analysisLayout.ColumnDefinitions[2].Width = new GridLength(0);
        var records = new StackPanel { Spacing = EditorSpacing.Sm, Margin = new Thickness(EditorSpacing.Xs) };
        if (_history.Records.Count == 0) records.Children.Add(Label("尚无运行记录"));
        foreach (var record in _history.Records.Reverse())
        {
            var info = record.Info;
            var button = AnalysisButton((info.Pinned ? "★ " : "") + info.Name,
                _history.Active?.Info.Id == info.Id, () => Run(() =>
                { RequireExperimentIdle(); _history.Select(info.Id); ApplyHistorySelection(); }));
            button.HorizontalAlignment = HorizontalAlignment.Stretch;
            ToolTip.SetTip(button, $"{record.Result.Samples.Count}/{record.Result.PlannedRuns} 个样本");
            records.Children.Add(button);
        }
        _analysisHistory.Content = Pane("实验历史", "Types/data", ScrollBody(records),
            XylExperimentPalette.Experiment, AnalysisButton("管理", false, () => Run(OpenHistory)));
    }

    private void ShowChartSettings(Control controls)
    {
        _analysisChartSettings.IsVisible = true;
        _analysisLayout.ColumnDefinitions[2].Width = new GridLength(218);
        _analysisChartSettings.Content = Pane("图表设置", "Types/data", ScrollBody(controls), XylExperimentPalette.Experiment);
    }
}