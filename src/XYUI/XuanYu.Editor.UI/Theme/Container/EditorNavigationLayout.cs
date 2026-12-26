using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class EditorNavigationLayout
{
    internal static Border DocumentTab(Button button, bool selected)
    {
        EditorControlStyles.ApplyButton(button);
        button.Height = EditorContainerStyles.HeaderHeight - 2;
        button.MinHeight = 0;
        button.Background = Brushes.Transparent;
        button.BorderThickness = new Thickness(0);
        button.Foreground = selected ? EditorTheme.Accent : EditorTheme.TextMain;
        button.FontWeight = selected ? FontWeight.SemiBold : FontWeight.Normal;
        button.Resources["ButtonBackgroundPointerOver"] = EditorTheme.Hover;
        button.Resources["ButtonForegroundPointerOver"] = button.Foreground;
        return new Border { Child = button, BorderThickness = new Thickness(0, 0, 0, 2),
            BorderBrush = selected ? EditorTheme.Accent : Brushes.Transparent };
    }

    private static Control LeftChevron()
    {
        var icon = EditorSelectionGlyphs.CreateChevronIcon(false);
        icon.RenderTransform = new ScaleTransform(-1, 1);
        icon.RenderTransformOrigin = RelativePoint.Center;
        return icon;
    }

    internal static void FillPagination(StackPanel bar, int page, int pages, Action<int> select)
    {
        bar.Children.Clear();
        void Add(string label, int target, bool active = false, Control? glyph = null)
        {
            var button = new Button { Content = label, MinWidth = EditorControlStyles.Height };
            EditorControlStyles.ApplyButton(button);
            TopToolRow.Paint(button, active);
            if (glyph is not null) { button.Content = glyph; ToolTip.SetTip(button, label); Avalonia.Automation.AutomationProperties.SetName(button, label); }
            button.Click += (_, _) => select(target);
            bar.Children.Add(button);
        }
        if (page > 0) Add("上一页", page - 1, glyph: LeftChevron());
        int[] visible = pages <= 5 ? Enumerable.Range(0, pages).ToArray() :
            new[] { 0, Math.Max(0, page - 1), page, Math.Min(pages - 1, page + 1), pages - 1 }
                .Distinct().OrderBy(i => i).ToArray();
        int previous = -1;
        foreach (int i in visible)
        {
            if (i - previous > 1) bar.Children.Add(new TextBlock { Text = "…",
                Foreground = EditorTheme.TextSub, VerticalAlignment = VerticalAlignment.Center });
            Add((i + 1).ToString(), i, i == page);
            previous = i;
        }
        if (page + 1 < pages) Add("下一页", page + 1, glyph: EditorSelectionGlyphs.CreateChevronIcon(false));
    }
}