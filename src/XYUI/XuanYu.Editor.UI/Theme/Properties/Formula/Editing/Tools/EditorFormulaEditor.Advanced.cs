using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private Control BuildAdvancedPanel()
    {
        var content = new StackPanel { Spacing = EditorSpacing.Sm };
        content.Children.Add(SectionLabel("当前表达式源码"));
        content.Children.Add(new Border
        {
            Background = EditorTheme.PanelBg,
            BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(1),
            CornerRadius = EditorControlStyles.RadiusCompact,
            Padding = new Thickness(EditorSpacing.Sm),
            Child = _advancedSource
        });
        content.Children.Add(SectionLabel("解析与试算诊断"));
        content.Children.Add(new Border
        {
            Background = EditorTheme.PanelBg,
            BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(1),
            CornerRadius = EditorControlStyles.RadiusCompact,
            Padding = new Thickness(EditorSpacing.Sm),
            Child = new ScrollViewer
            {
                Content = _advancedDiagnostics,
                Height = 28,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled
            }
        });
        return content;
    }
}
