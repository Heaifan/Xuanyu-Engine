using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private string? _selectedFunction;
    private Action? _refreshSelectedCard;

    private Button BuildFunctionCard(string name, string signature, string description, string category)
    {
        var title = new TextBlock { Text = signature, FontWeight = FontWeight.SemiBold,
            FontSize = 14, TextWrapping = TextWrapping.Wrap };
        var details = new StackPanel { Spacing = 2 };
        details.Children.Add(title);
        details.Children.Add(new TextBlock { Text = description, FontSize = EditorFontStyles.Caption,
            Foreground = EditorTheme.TextSub, TextWrapping = TextWrapping.Wrap });
        var tag = new TextBlock { Text = category, FontSize = EditorFontStyles.Caption,
            Foreground = EditorTheme.TextSub, VerticalAlignment = VerticalAlignment.Center };
        var insert = new Border { Background = EditorTheme.AccentSoft, CornerRadius = new CornerRadius(4),
            Padding = new Thickness(5, 4), Child = new TextBlock { Text = "插入",
                Foreground = EditorButtonPalette.SelectedForeground, FontSize = EditorFontStyles.Caption } };
        var actions = new StackPanel { Spacing = 2, HorizontalAlignment = HorizontalAlignment.Center,
            Children = { tag, insert } };
        var body = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 4 };
        EditorPropertyChoices.Place(body, details, 0);
        EditorPropertyChoices.Place(body, actions, 1);
        var frame = new Border { Child = body, CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1), Padding = new Thickness(8, 6) };
        var button = new Button { Padding = new Thickness(0), MinHeight = 52,
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(0, 0, 0, EditorSpacing.Xs),
            Template = new FuncControlTemplate<Button>((_, _) => frame) };
        void Refresh()
        {
            bool active = button.IsPointerOver || button.IsFocused || _selectedFunction == name;
            frame.Background = active ? EditorTheme.AccentSoft : EditorTheme.PanelBg;
            frame.BorderBrush = active ? EditorButtonPalette.SelectedForeground : EditorTheme.Border;
            title.Foreground = active ? EditorButtonPalette.SelectedForeground : EditorTheme.TextMain;
            insert.IsVisible = active;
            tag.IsVisible = !active;
        }
        ToolTip.SetPlacement(button, PlacementMode.Right);
        ToolTip.SetShowDelay(button, 350);
        button.PointerEntered += (_, _) =>
        {
            var curve = XylFormulaCurveView.ForFunction(XylFormulaCatalog.Functions.First(f => f.Name == name));
            curve.Width = 184;
            curve.Height = 64;
            curve.MinWidth = 0;
            curve.MinHeight = 0;
            var preview = new StackPanel { Spacing = EditorSpacing.Xs, Width = 196 };
            preview.Children.Add(new TextBlock { Text = signature, FontWeight = FontWeight.SemiBold,
                Foreground = EditorTheme.TextMain, TextWrapping = TextWrapping.Wrap });
            preview.Children.Add(curve);
            preview.Children.Add(new TextBlock { Text = description, Foreground = EditorTheme.TextSub,
                FontSize = EditorFontStyles.Caption, TextWrapping = TextWrapping.Wrap });
            ToolTip.SetTip(button, new Border { Background = EditorTheme.PanelBg,
                BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1),
                CornerRadius = EditorControlStyles.Radius, Padding = new Thickness(EditorSpacing.Sm),
                Child = preview });
            Refresh();
        };
        button.PointerExited += (_, _) => Refresh();
        button.GotFocus += (_, _) => Refresh();
        button.LostFocus += (_, _) => Refresh();
        button.Click += (_, _) =>
        {
            var previous = _refreshSelectedCard;
            _selectedFunction = name;
            _refreshSelectedCard = Refresh;
            previous?.Invoke();
            Refresh();
            Insert(name + "()", name.Length + 1);
        };
        if (_selectedFunction == name) _refreshSelectedCard = Refresh;
        Refresh();
        return button;
    }
}
