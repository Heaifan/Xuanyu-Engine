using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Input.Platform;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorSourceCore
{
    public Button WrapButton() => EditorCodeStyles.Icon("切换自动换行",
        "M2 3H14 M2 7H11 Q15 7 15 11 Q15 14 11 14H5 M8 11L5 14L8 16", () => WordWrap = !WordWrap);

    public Control BuildView(TextBlock feedback, TextBlock position, Action format,
        Action discard, Action<string> report)
    {
        var tools = EditorCodeStyles.Toolbar();
        tools.Children.Add(SearchButton());
        tools.Children.Add(EditorCodeStyles.Icon("格式化 JSON", "M5 2L2 5V7L1 8L2 9V11L5 14 M11 2L14 5V7L15 8L14 9V11L11 14", format));
        tools.Children.Add(CopyButton(report, "复制 JSON"));
        tools.Children.Add(WrapButton());
        tools.Children.Add(EditorCodeStyles.Icon("放弃草稿", "M3 3L13 13 M13 3L3 13", discard));
        return ComposeView(tools, feedback, position);
    }

    public Control BuildView(TextBlock feedback, TextBlock position, Action<string> report)
    {
        var tools = EditorCodeStyles.Toolbar();
        tools.Background = EditorTheme.PanelBg;
        tools.Children.Add(SearchButton());
        var undo = EditorCodeStyles.Icon("撤销 (Ctrl+Z)", "M7 5L3 9L7 13 M3 9H10A4 4 0 0 1 10 17H8", () => Undo());
        var redo = EditorCodeStyles.Icon("重做 (Ctrl+Y)", "M9 5L13 9L9 13 M13 9H6A4 4 0 0 0 6 17H8", () => Redo());
        undo.IsEnabled = CanUndo;
        redo.IsEnabled = CanRedo;
        TextChanged += (_, _) => { undo.IsEnabled = CanUndo; redo.IsEnabled = CanRedo; };
        tools.Children.Add(undo);
        tools.Children.Add(redo);
        tools.Children.Add(CopyButton(report, "复制表达式"));
        tools.Children.Add(WrapButton());
        return ComposeView(tools, feedback, position);
    }

    private Button CopyButton(Action<string> report, string label)
    {
        var copy = EditorCodeStyles.Icon(label, "M5 5H14V14H5Z M2 11V2H11", null);
        copy.Click += async (_, _) =>
        {
            try { if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard) await clipboard.SetTextAsync(Text); }
            catch (Exception error) { report(error.Message); }
        };
        return copy;
    }

    private Control ComposeView(Control tools, TextBlock feedback, TextBlock position)
    {
        var root = new Grid { RowDefinitions = new("Auto,*,Auto") };
        var footer = EditorCodeStyles.Footer(feedback, position);
        Grid.SetRow(this, 1);
        Grid.SetRow(footer, 2);
        root.Children.Add(tools);
        root.Children.Add(this);
        root.Children.Add(footer);
        return root;
    }
}
