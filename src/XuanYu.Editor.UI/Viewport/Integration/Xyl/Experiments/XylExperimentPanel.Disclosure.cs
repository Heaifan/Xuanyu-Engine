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
        var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        void Paint(bool open)
        {
            content.Children.Clear();
            content.Children.Add(LeftSvgIcon.Create(open ? "Controls/chevron-down" : "Controls/chevron-right", 12));
            if (title.Length > 0) content.Children.Add(Label(title));
        }
        var button = new Button { Content = content, Padding = new Thickness(4), Height = 28, MinWidth = 0,
            Background = Brushes.Transparent, BorderThickness = new Thickness(0) };
        ToolTip.SetTip(button, "展开 / 折叠"); Paint(expanded);
        button.Click += (_, _) => Paint(toggle()); return button;
    }
}