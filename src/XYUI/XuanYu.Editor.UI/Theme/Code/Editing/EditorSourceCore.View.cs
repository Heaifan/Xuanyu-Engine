using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Input.Platform;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorSourceCore
{
    public Control BuildView(TextBlock feedback, TextBlock position, Action format,
        Action discard, Action<string> report)
    {
        var root = new Grid { RowDefinitions = new("32,*,Auto") };
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3,
            Background = EditorTheme.PanelHeaderBg };
        tools.Children.Add(SearchButton());
        tools.Children.Add(EditorCodeStyles.Icon("格式化 JSON", "M5 2L2 5V7L1 8L2 9V11L5 14 M11 2L14 5V7L15 8L14 9V11L11 14", format));
        var copy = EditorCodeStyles.Icon("复制 JSON", "M5 5H14V14H5Z M2 11V2H11", null);
        copy.Click += async (_, _) =>
        {
            try { if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard) await clipboard.SetTextAsync(Text); }
            catch (Exception error) { report(error.Message); }
        };
        tools.Children.Add(copy);
        tools.Children.Add(EditorCodeStyles.Icon("切换自动换行", "M2 3H14 M2 7H11 Q15 7 15 11 Q15 14 11 14H5 M8 11L5 14L8 16", () => WordWrap = !WordWrap));
        tools.Children.Add(EditorCodeStyles.Icon("放弃草稿", "M3 3L13 13 M13 3L3 13", discard));
        var footer = EditorCodeStyles.Footer(feedback, position);
        Grid.SetRow(this, 1); Grid.SetRow(footer, 2);
        root.Children.Add(tools); root.Children.Add(this); root.Children.Add(footer);
        return root;
    }
}
