using Avalonia;
using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private Control BuildAdvancedPanel()
    {
        var content = new StackPanel { Spacing = EditorSpacing.Sm };
        content.Children.Add(SectionLabel("当前表达式源码"));
        content.Children.Add(new Border { Background = EditorTheme.PanelHeaderBg,
            Padding = new Thickness(EditorSpacing.Sm), Child = _advancedSource });
        content.Children.Add(SectionLabel("解析与试算诊断"));
        content.Children.Add(_advancedDiagnostics);
        return new Expander { Header = "高级模式 · 源码 / 诊断", IsExpanded = false, Content = content };
    }
}
