using System.Globalization;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class SimulationTimelinePanel
{
    private void OpenMechanismDetails(string name, bool isEvent, IReadOnlyList<XyrMechanismExecution> hits)
    {
        var picker = new ComboBox { ItemsSource = hits.Select((item, index) =>
            $"#{index + 1} · Tick {item.Tick}").ToArray(), HorizontalAlignment = HorizontalAlignment.Stretch };
        var rows = new StackPanel();
        var outputs = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            FontFamily = EditorFontStyles.Code, FontSize = EditorFontStyles.CodeBody, MinHeight = 110, MaxHeight = 200 };
        ScrollViewer.SetVerticalScrollBarVisibility(outputs, ScrollBarVisibility.Auto);
        var content = new StackPanel { Width = 460, Spacing = 10, Children = {
            DetailHeading($"选中位置 · {hits.Count} 条执行记录"), picker,
            DetailHeading("基本信息"), EditorContainerLayout.Frame(rows),
            DetailHeading("执行输出（只读）"), outputs } };
        var close = new Button { Content = "关闭" }; EditorControlStyles.ApplyButton(close);
        var dialog = new CenteredEditorDialog { Title = "机制执行详情", Content = content, Footer = close };
        close.Click += (_, _) => dialog.Hide();
        picker.SelectionChanged += (_, _) =>
        {
            if (picker.SelectedIndex < 0) return;
            var item = hits[picker.SelectedIndex];
            rows.Children.Clear();
            AddDetailRow(rows, "机制名称", name);
            AddDetailRow(rows, "机制 GUID", item.MechanismId);
            AddDetailRow(rows, "触发类型", isEvent ? "事件触发" : "周期触发");
            AddDetailRow(rows, "执行时间", $"{_view.Window.SecondsLabel(item.Tick, true)} · Tick {item.Tick}");
            outputs.Text = item.Result.Outputs.Count == 0 ? "无输出" : string.Join(Environment.NewLine,
                item.Result.Outputs.Select(pair => pair.Key + " = " + (pair.Value.IsBoolean
                    ? (pair.Value.AsBoolean() ? "true" : "false")
                    : pair.Value.AsNumber().ToString("R", CultureInfo.InvariantCulture))));
        };
        picker.SelectedIndex = 0;
        dialog.ShowAt(_view);
    }
}