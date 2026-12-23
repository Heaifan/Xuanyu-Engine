using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal static class EditorPropertyChoices
{
    public static ComboBox Choice(IEnumerable<string> values, int selected, double minimumWidth = 0)
    {
        var combo = new ComboBox { ItemsSource = values.ToArray(), SelectedIndex = selected };
        EditorSelectionStyles.ApplyCombo(combo);
        combo.MinWidth = minimumWidth;
        combo.Padding = new Thickness(5, 0);
        return combo;
    }
    public static Button DropDownButton(string tip, Action action)
    {
        var button = Button("", tip, action);
        button.Content = EditorSelectionGlyphs.CreateDropDownIcon();
        button.Width = button.MinWidth = EditorControlStyles.Height;
        button.Padding = new Thickness(0);
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.VerticalContentAlignment = VerticalAlignment.Center;
        button.Background = EditorTheme.InputBg;
        button.Resources["ButtonBackgroundPointerOver"] = EditorTheme.Hover;
        button.Resources["ButtonBackgroundPressed"] = EditorTheme.Pressed;
        return button;
    }
    public static Button Button(string text, string tip, Action action)
    {
        var button = new Button { Content = text }; TopToolRow.StyleButton(button);
        button.MinWidth = 0; button.MinHeight = 0; button.Height = 28;
        button.Padding = new Thickness(6, 0); ToolTip.SetTip(button, tip);
        button.Click += (_, _) => action(); return button;
    }
    public static void Place(Grid grid, Control item, int column, int row = 0)
    { Grid.SetColumn(item, column); Grid.SetRow(item, row); grid.Children.Add(item); }
}