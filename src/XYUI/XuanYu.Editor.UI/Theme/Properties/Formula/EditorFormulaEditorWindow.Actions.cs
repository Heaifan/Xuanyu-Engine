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
        var body = new StackPanel { Spacing = EditorSpacing.Sm };
        if (!string.IsNullOrWhiteSpace(description))
            body.Children.Add(new TextBlock { Text = description, TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                Foreground = EditorTheme.TextSub });
        body.Children.Add(editor);
        body.Children.Add(error);

        var footer = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Md };
        footer.Children.Add(EditorPropertyChoices.Button("取消", "保留原公式", Hide));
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
            }
        });
        EditorPrimaryButtonStyle.Apply(confirm);
        footer.Children.Add(confirm);
        ShowAt(anchor, title, body, footer);
    }
}
