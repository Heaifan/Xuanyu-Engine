using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class SimulationTimelinePanel
{
    private void OpenEventDetails(IReadOnlyList<XyrScheduledEvent> hits)
    {
        var session = _wb.Simulation;
        var run = session.RunningWorld;
        var picker = new ComboBox { ItemsSource = hits.Select(item =>
            $"#{item.Id} · {_view.Window.SecondsLabel(item.DueTick, true)} · {item.EventType.Name}").ToArray(),
            HorizontalAlignment = HorizontalAlignment.Stretch };
        var status = new TextBlock { Foreground = EditorTheme.TextSub, FontFamily = EditorFontStyles.Ui,
            FontSize = EditorFontStyles.Secondary };
        var metadata = new StackPanel { Spacing = 0 };
        var payload = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            FontFamily = EditorFontStyles.Code, FontSize = EditorFontStyles.CodeBody, MinHeight = 110, MaxHeight = 200 };
        ScrollViewer.SetVerticalScrollBarVisibility(payload, ScrollBarVisibility.Auto);
        var content = new StackPanel { Width = 460, Spacing = 10, Children = {
            DetailHeading($"选中位置 · {hits.Count} 个预约"), picker, status,
            DetailHeading("基本信息"), EditorContainerLayout.Frame(metadata),
            DetailHeading("事件数据（JSON · 只读）"), payload } };
        var close = new Button { Content = "关闭" }; EditorControlStyles.ApplyButton(close);
        var dialog = new CenteredEditorDialog { Title = "预约事件详情", Content = content, Footer = close };
        close.Click += (_, _) => dialog.Hide();
        void Select()
        {
            if (picker.SelectedIndex < 0) return;
            metadata.Children.Clear(); payload.Text = "";
            var item = hits[picker.SelectedIndex];
            if (!ReferenceEquals(run, session.RunningWorld))
            { status.Text = "模拟会话已结束"; return; }
            if (!session.EventQueue.TryGet(item.Id, out var current))
            { status.Text = "预约已结束或取消"; return; }
            item = current;
            _view.LocateEvent(item);
            status.Text = "待触发 · 已定位至目标时间";
            AddDetailRow(metadata, "预约编号", $"#{item.Id}");
            AddDetailRow(metadata, "事件类型", item.EventType.FullName ?? item.EventType.Name);
            AddDetailRow(metadata, "触发时间", $"{_view.Window.SecondsLabel(item.DueTick, true)} · Tick {item.DueTick}");
            AddDetailRow(metadata, "来源实体", item.SourceId is Guid id ? run?.Find(id)?.Name ?? "未找到实体" : "无");
            AddDetailRow(metadata, "来源 GUID", item.SourceId?.ToString() ?? "—");
            try
            {
                payload.Text = _events.TryDescribePayload(item.Id, out string json) ? json : "预约已结束或取消。";
            }
            catch (Exception error) { payload.Text = $"此数据无法显示为 JSON：{error.Message}"; }
        }
        picker.SelectionChanged += (_, _) => Select();
        picker.SelectedIndex = 0;
        dialog.ShowAt(_eventFilter);
    }

    private static TextBlock DetailHeading(string title) => new() { Text = title,
        FontFamily = EditorFontStyles.Ui, FontSize = EditorFontStyles.Secondary, FontWeight = FontWeight.SemiBold, Foreground = EditorTheme.TextMain };

    private static void AddDetailRow(Panel rows, string label, string value)
    {
        var grid = new Grid { ColumnDefinitions = new("90,*"), ColumnSpacing = 8 };
        grid.Children.Add(new TextBlock { Text = label, Foreground = EditorTheme.TextSub,
            VerticalAlignment = VerticalAlignment.Center });
        var text = new SelectableTextBlock { Text = value, Foreground = EditorTheme.TextMain,
            TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(text, 1); grid.Children.Add(text);
        rows.Children.Add(new Border { Child = grid, Padding = new Thickness(8, 5),
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0, 0, 0, 1) });
    }
}