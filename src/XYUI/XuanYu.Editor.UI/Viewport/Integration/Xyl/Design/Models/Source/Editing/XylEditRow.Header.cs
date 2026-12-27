using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class XylEditRow
{
    public static Control Header(bool output)
    {
        var row = XylWorkspaceVisuals.TableCells(Columns);
        string[] names = ["标识符", "类型", output ? "表达式" : "默认值", "单位", "描述", ""];
        for (int i = 0; i < names.Length; i++)
        {
            var caption = XylWorkspaceVisuals.TableCaption(names[i]);
            if (output && i == 2) caption.Margin = new Thickness(34, 0, 0, 0);
            Add(row, caption, i);
        }
        return new Border { Child = row, Padding = new Thickness(EditorSpacing.Sm, EditorSpacing.Xs), Background = EditorTheme.PanelHeaderBg,
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0, 0, 0, 1) };
    }

}