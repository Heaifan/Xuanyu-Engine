using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace XuanYu.Editor.UI;

internal sealed record EditorCommandMenuOption(string Label, string IconPath, Action Select, bool IsSelected = false);

internal static class EditorCommandMenu
{
    public static void Show(Control anchor, IReadOnlyList<EditorCommandMenuOption> options)
    {
        var flyout = new Flyout { Placement = PlacementMode.BottomEdgeAlignedRight };
        var body = new StackPanel { Width = 176, Spacing = 2 };
        foreach (var option in options)
        {
            var button = new Button
            {
                Height = EditorMenuStyles.RowHeight,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(8, 0),
                Background = option.IsSelected ? EditorTheme.Hover : Brushes.Transparent,
                Content = CreateContent(option)
            };
            EditorToolStyles.ApplyButton(button);
            button.Click += (_, _) =>
            {
                flyout.Hide();
                option.Select();
            };
            body.Children.Add(button);
        }

        flyout.Content = body;
        body.AttachedToVisualTree += (_, _) =>
        {
            if (body.FindAncestorOfType<FlyoutPresenter>() is not { } presenter) return;
            presenter.Background = EditorTheme.PanelBg;
            presenter.BorderBrush = EditorTheme.Border;
            presenter.BorderThickness = new Thickness(1);
            presenter.Padding = new Thickness(4);
        };
        flyout.ShowAt(anchor);
    }

    private static Control CreateContent(EditorCommandMenuOption option)
    {
        return new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                EditorIconGlyphs.Create(option.IconPath, 14, option.IsSelected ? EditorTheme.Accent : EditorTheme.TextSub),
                new TextBlock
                {
                    Text = option.Label,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = EditorTheme.TextMain
                }
            }
        };
    }
}
