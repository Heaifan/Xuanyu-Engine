using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private Button BuildFunctionCard(string name, string signature, string description)
    {
        var details = new StackPanel { Spacing = 2 };
        details.Children.Add(new TextBlock
        {
            Text = signature,
            FontWeight = FontWeight.SemiBold,
            Foreground = EditorTheme.TextMain
        });
        details.Children.Add(new TextBlock
        {
            Text = description,
            FontSize = EditorFontStyles.Caption,
            Foreground = EditorTheme.TextSub,
            TextWrapping = TextWrapping.Wrap
        });
        var button = InsertButton("", signature + " · " + description,
            () => Insert(name + "()", name.Length + 1));
        button.Content = details;
        button.Height = double.NaN;
        button.MinHeight = 46;
        button.Margin = new Thickness(0, 0, 0, EditorSpacing.Xs);
        button.Background = EditorTheme.PanelBg;
        button.BorderThickness = new Thickness(1);
        button.BorderBrush = EditorTheme.Border;
        button.CornerRadius = EditorControlStyles.Radius;
        button.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Left;
        button.Padding = new Thickness(EditorSpacing.Sm, 3);
        button.PointerEntered += (_, _) => SetCardState(button, true);
        button.PointerExited += (_, _) => SetCardState(button, false);
        button.GotFocus += (_, _) => SetCardFocus(button, true);
        button.LostFocus += (_, _) => SetCardFocus(button, false);
        return button;
    }

    private static void SetCardState(Button button, bool hovered)
    {
        button.Background = hovered ? EditorTheme.AccentSoft : EditorTheme.PanelBg;
        button.BorderBrush = hovered ? EditorButtonPalette.SelectedForeground : EditorTheme.Border;
    }

    private static void SetCardFocus(Button button, bool focused)
    {
        if (!button.IsPointerOver)
            button.Background = focused ? EditorTheme.AccentSoft : EditorTheme.PanelBg;
        button.BorderBrush = focused ? EditorButtonPalette.SelectedForeground : EditorTheme.Border;
    }
}
