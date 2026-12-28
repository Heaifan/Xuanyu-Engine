using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditorWindow
{
    internal void ShowFormulaAt(Control anchor, string title, EditorFormulaEditor editor,
        Action<string> commit, string? description = null)
    {
        var error = new TextBlock
        {
            Foreground = EditorTheme.Error,
            TextWrapping = Avalonia.Media.TextWrapping.Wrap
        };
        // 纵向 StackPanel 会按全部函数的高度测量编辑器，导致列表失去有限视口。
        var body = new Grid { RowDefinitions = new("Auto,*,Auto") };
        if (!string.IsNullOrWhiteSpace(description))
            body.Children.Add(new TextBlock { Text = description, TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                Foreground = EditorTheme.TextSub });
        Grid.SetRow(editor, 1);
        body.Children.Add(editor);
        var messages = new ScrollViewer { Content = error, MaxHeight = 40, IsVisible = false };
        Grid.SetRow(messages, 2);
        body.Children.Add(messages);
        editor.ExpressionChanged += () => messages.IsVisible = false;

        var footer = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Md };
        var cancel = EditorPropertyChoices.Button("取消", "保留原公式", Hide);
        cancel.MinWidth = 72;
        footer.Children.Add(cancel);
        var confirm = EditorPropertyChoices.Button("确定", "校验并应用公式", () =>
        {
            try
            {
                commit(editor.Accept());
                Hide();
            }
            catch (Exception exception)
            {
                error.Text = exception.Message;
                messages.IsVisible = true;
            }
        });
        confirm.MinWidth = 72;
        EditorPrimaryButtonStyle.Apply(confirm);
        footer.Children.Add(confirm);
        editor.SetWindowActions(footer);
        ShowAt(anchor, title, body);
    }
}
