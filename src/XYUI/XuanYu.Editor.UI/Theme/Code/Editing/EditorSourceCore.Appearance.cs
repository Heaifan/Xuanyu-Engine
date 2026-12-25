using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorSourceCore
{
    private void ApplySourceAppearance()
    {
        Resources["ScrollBarSize"] = 10d;
        Resources["ScrollBarPanningThumbBackground"] = EditorTheme.Border;
        Resources["ScrollBarThumbFillPointerOver"] = EditorTheme.TextSub;
        Resources["ScrollBarThumbFillPressed"] = EditorTheme.Accent;
        Resources["ScrollBarTrackFill"] = EditorTheme.PanelHeaderBg;
        var undo = SourceMenuItem("撤销", () => Undo());
        var redo = SourceMenuItem("重做", () => Redo());
        var cut = SourceMenuItem("剪切", Cut);
        var copy = SourceMenuItem("复制", Copy);
        var paste = SourceMenuItem("粘贴", Paste);
        var menu = new ContextMenu
        {
            Background = EditorTheme.PanelBg,
            Foreground = EditorTheme.TextMain,
            FontFamily = EditorFontStyles.Ui,
            FontSize = EditorFontStyles.Secondary,
            ItemsSource = new Control[] { undo, redo, new Separator(), cut, copy, paste,
                new Separator(), SourceMenuItem("全选", SelectAll),
                SourceMenuItem("查找", () => SearchPanel.Open()) }
        };
        menu.Opened += (_, _) =>
        {
            undo.IsEnabled = !IsReadOnly && CanUndo;
            redo.IsEnabled = !IsReadOnly && CanRedo;
            cut.IsEnabled = !IsReadOnly && SelectionLength > 0;
            copy.IsEnabled = SelectionLength > 0;
            paste.IsEnabled = !IsReadOnly && CanPaste;
        };
        TextArea.ContextMenu = menu;
    }

    private static MenuItem SourceMenuItem(string title, Action action)
    {
        var item = new MenuItem { Header = title };
        item.Click += (_, _) => action();
        return item;
    }
}
