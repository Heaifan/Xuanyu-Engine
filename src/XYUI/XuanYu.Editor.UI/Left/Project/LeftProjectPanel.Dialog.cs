using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    internal bool IsSimulating => _wb.IsSimulating;
    internal void ShowPrompt(string title, string message, Control? input,
        string confirmLabel, Action commit, Control? anchor = null, double maxWidth = 360, Action<Action>? bindConfirm = null,
        bool dangerous = false)
    {
        var content = new StackPanel { Spacing = 8, MaxWidth = maxWidth };
        content.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap });
        if (input is not null) content.Children.Add(input);
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = EditorTheme.TextSub };
        content.Children.Add(error);
        var cancel = new Button { Content = "取消" };
        var confirm = new Button { Content = confirmLabel, IsDefault = input is TextBox { AcceptsReturn: false } };
        EditorControlStyles.ApplyButton(cancel);
        EditorControlStyles.ApplyButton(confirm);
        if (dangerous) EditorDangerButtonStyle.Apply(confirm);
        else EditorPrimaryButtonStyle.Apply(confirm);
        var footer = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        footer.Children.Add(cancel); footer.Children.Add(confirm);
        var dialog = new CenteredEditorDialog { Title = title, Content = content, Footer = footer };
        cancel.Click += (_, _) => dialog.Hide();
        void Confirm()
        {
            try
            {
                if (_wb.IsSimulating) throw new InvalidOperationException("请先停止模拟。");
                commit();
                dialog.Hide();
            }
            catch (Exception exception)
            {
                error.Text = exception.Message;
                _wb.Log.Write($"[XYA/项目] 操作失败：{exception.Message}");
            }
        }
        confirm.Click += (_, _) => Confirm(); bindConfirm?.Invoke(Confirm);
        dialog.ShowAt(anchor ?? (Control?)ProjectDialogOwner ?? this);
    }
    private void ShowDeletionBlocked(string message)
    {
        var content = new ScrollViewer { MaxHeight = 360, MaxWidth = 520,
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap } };
        var close = new Button { Content = "关闭" };
        EditorControlStyles.ApplyButton(close);
        var footer = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        footer.Children.Add(close);
        var dialog = new CenteredEditorDialog { Title = "禁止删除资源", Content = content, Footer = footer };
        close.Click += (_, _) => dialog.Hide();
        dialog.ShowAt((Control?)ProjectDialogOwner ?? this);
    }
}