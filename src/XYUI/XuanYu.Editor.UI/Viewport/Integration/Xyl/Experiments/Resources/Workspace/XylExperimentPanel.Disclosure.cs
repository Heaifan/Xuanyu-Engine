using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private static Button Disclosure(bool expanded, string title, Func<bool> toggle)
    {
        var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs };
        void Paint(bool open)
        {
            content.Children.Clear();
            content.Children.Add(EditorSelectionGlyphs.CreateChevronIcon(open));
            if (title.Length > 0) content.Children.Add(Label(title));
        }
        var button = new Button { Content = content, Padding = new Thickness(EditorSpacing.Xs), Height = 28, MinWidth = 0,
            Background = Brushes.Transparent, BorderThickness = new Thickness(0) };
        ToolTip.SetTip(button, "展开 / 折叠"); Paint(expanded);
        button.Click += (_, _) => Paint(toggle()); return button;
    }
}