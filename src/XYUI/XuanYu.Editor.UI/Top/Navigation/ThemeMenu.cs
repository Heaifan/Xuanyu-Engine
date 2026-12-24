using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal static class ThemeMenu
{
    public static MenuItem Create()
    {
        var items = Enum.GetValues<EditorThemeMode>().Select(mode =>
        {
            var item = new MenuItem
            {
                Header = mode switch
                {
                    EditorThemeMode.Light => "浅色主题",
                    EditorThemeMode.Dark => "深色主题",
                    _ => "跟随系统"
                },
                ToggleType = MenuItemToggleType.Radio,
                GroupName = "EditorThemeMode",
                IsChecked = EditorThemeManager.Mode == mode,
                Tag = mode
            };
            item.Click += (_, _) => EditorThemeManager.SetMode(mode);
            return item;
        }).ToArray();

        void Refresh()
        {
            foreach (var item in items)
                item.IsChecked = EditorThemeManager.Mode == (EditorThemeMode)item.Tag!;
        }

        EditorThemeManager.ModeChanged += Refresh;
        return new MenuItem { Header = "外观主题", ItemsSource = items };
    }
}
