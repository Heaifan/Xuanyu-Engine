using Avalonia;
using Avalonia.Input.Platform;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class ProjectWorkspaceCenter
{
    private Control PreviewHeader(ProjectFileNode node, TextBlock subtitle)
    {
        var title = Heading(node.Name, 21); title.TextAlignment = TextAlignment.Left;
        var labels = new StackPanel { Spacing = 4, Children = { title, subtitle } };
        var copy = PreviewCopyButton("复制路径", node.Path); ToolTip.SetTip(copy, node.Path);
        var row = new Grid { ColumnDefinitions = new("44,*,Auto"), ColumnSpacing = 8 };
        row.Children.Add(LeftSvgIcon.Create(LeftSvgIcon.ForFileName(node.Name), 36));
        Grid.SetColumn(labels, 1); row.Children.Add(labels);
        Grid.SetColumn(copy, 2); row.Children.Add(copy);
        return new StackPanel { Spacing = 10, Children = { row, new Border { Height = 1, Background = EditorTheme.Border } } };
    }

    private Button PreviewCopyButton(string label, string text)
    {
        var button = new Button { Content = label, VerticalAlignment = VerticalAlignment.Center };
        EditorControlStyles.ApplyButton(button);
        button.Click += async (_, _) =>
        {
            try { if (TopLevel.GetTopLevel(button)?.Clipboard is { } clipboard) await clipboard.SetTextAsync(text); }
            catch (Exception error) { _wb.Log.Write($"[XYA/预览] 复制失败：{error.Message}"); }
        };
        return button;
    }

    private static Control PreviewStats(params (string Label, string Value)[] values)
    {
        var grid = new Grid { ColumnDefinitions = new(string.Join(",", values.Select(_ => "*"))), ColumnSpacing = 8 };
        for (int i = 0; i < values.Length; i++)
        {
            var title = Heading(values[i].Value, 17); title.TextAlignment = TextAlignment.Left;
            var body = new StackPanel { Margin = new Thickness(10, 8), Spacing = 5,
                Children = { Detail(values[i].Label), title } };
            var card = EditorContainerLayout.Frame(body);
            Grid.SetColumn(card, i); grid.Children.Add(card);
        }
        return grid;
    }

    private static Control PreviewSection(string title, Control content) => EditorContainerLayout.Section(title, content);

    private static Control PreviewTable(string columns, string[] headers, IEnumerable<string[]> rows)
    {
        var table = new StackPanel();
        table.Children.Add(PreviewTableRow(columns, headers, true));
        foreach (var row in rows) table.Children.Add(PreviewTableRow(columns, row, false));
        if (table.Children.Count == 1) table.Children.Add(new Border { Padding = new Thickness(10), Child = Detail("暂无数据") });
        return table;
    }

    private static Control PreviewTableRow(string columns, string[] values, bool heading)
    {
        var row = new Grid { ColumnDefinitions = new(columns), ColumnSpacing = 6,
            Background = heading ? EditorTheme.PanelHeaderBg : EditorTheme.PanelBg };
        for (int i = 0; i < values.Length; i++)
        {
            var text = new TextBlock { Text = values[i], Margin = new Thickness(8, 6), TextWrapping = TextWrapping.Wrap,
                FontSize = 12, FontWeight = heading ? FontWeight.SemiBold : FontWeight.Normal };
            Grid.SetColumn(text, i); row.Children.Add(text);
        }
        return new Border { Child = row, BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0, 0, 0, 1) };
    }

    private static Control PreviewNote(string text) => new Border { Background = EditorTheme.PanelHeaderBg,
        CornerRadius = EditorControlStyles.Radius, Padding = new Thickness(10), Child = Detail(text) };

    private static string PreviewCount(int? count) => count?.ToString() ?? "—";
    private static string PreviewValue(string value) => string.IsNullOrWhiteSpace(value) ? "—" : value;
}