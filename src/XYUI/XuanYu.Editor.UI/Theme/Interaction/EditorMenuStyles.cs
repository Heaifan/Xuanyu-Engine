using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace XuanYu.Editor.UI;

public static class EditorMenuStyles
{
    public const double RowHeight = 28;

    public static ContextMenu Create(IEnumerable<(string Header, Action Action)> commands)
    {
        var menu = new ContextMenu();
        foreach (var command in commands)
        {
            var item = new MenuItem { Header = command.Header };
            item.Click += (_, _) => command.Action();
            menu.Items.Add(item);
        }
        return menu;
    }

    public static void Install(Application app)
    {
        var r = app.Resources;
        r["MenuFlyoutPresenterBackground"] = EditorTheme.PanelBg;
        r["MenuFlyoutPresenterBorderBrush"] = EditorTheme.Border;
        r["MenuFlyoutPresenterBorderThemeThickness"] = new Thickness(1);
        r["MenuFlyoutPresenterThemePadding"] = new Thickness(2);
        r["MenuFlyoutScrollerMargin"] = new Thickness(0);
        r["MenuFlyoutItemBackground"] = Brushes.Transparent;
        r["MenuFlyoutItemForeground"] = EditorTheme.TextMain;
        r["MenuFlyoutItemBackgroundPointerOver"] = EditorTheme.Hover;
        r["MenuFlyoutItemForegroundPointerOver"] = EditorTheme.TextMain;
        r["MenuFlyoutItemBackgroundPressed"] = EditorTheme.Pressed;
        r["MenuFlyoutItemForegroundPressed"] = EditorTheme.TextMain;
        r["MenuFlyoutSubItemChevron"] = EditorTheme.TextSub;
        r["MenuFlyoutSubItemChevronPointerOver"] = EditorTheme.TextMain;
        r["MenuFlyoutSubItemChevronSubMenuOpened"] = EditorTheme.TextMain;
        r["MenuFlyoutItemKeyboardAcceleratorTextForeground"] = EditorTheme.TextSub;
        r["MenuFlyoutItemKeyboardAcceleratorTextForegroundPointerOver"] = EditorTheme.TextMain;
        app.Styles.Add(new Style(s => s.OfType<Menu>())
        {
            Setters = { new Setter(Menu.MinHeightProperty, RowHeight),
                new Setter(Menu.FontSizeProperty, EditorControlStyles.FontSize),
                new Setter(Menu.BackgroundProperty, EditorTheme.PanelBg),
                new Setter(Menu.ForegroundProperty, EditorTheme.TextMain) }
        });
        app.Styles.Add(new Style(s => s.OfType<MenuItem>())
        {
            Setters = { new Setter(MenuItem.MinHeightProperty, RowHeight),
                new Setter(MenuItem.FontSizeProperty, EditorControlStyles.FontSize),
                new Setter(MenuItem.PaddingProperty, new Thickness(6, 1, 5, 1)) }
        });
        app.Styles.Add(new Style(s => s.OfType<ContextMenu>())
        {
            Setters = { new Setter(ContextMenu.BackgroundProperty, EditorTheme.PanelBg),
                new Setter(ContextMenu.ForegroundProperty, EditorTheme.TextMain),
                new Setter(ContextMenu.BorderBrushProperty, EditorTheme.Border),
                new Setter(ContextMenu.BorderThicknessProperty, new Thickness(1)),
                new Setter(ContextMenu.CornerRadiusProperty, EditorControlStyles.Radius),
                new Setter(ContextMenu.PaddingProperty, new Thickness(2)),
                new Setter(ContextMenu.FontSizeProperty, EditorControlStyles.FontSize) }
        });
    }
}