using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI.Top.Shortcuts;

internal static partial class ShortcutSettingsDialog
{
    private static ListBox CreateScope()
    {
        var list = new ListBox { Background = EditorTheme.PanelHeaderBg, BorderThickness = new Thickness(0) };
        string[] labels = ["全部命令", "全局操作", "编辑操作", "工作域导航", "模拟控制", "资源管理", "视口操作", "布局控制", "专业工作台", "XYR 专业", "XYV 专业"];
        string[] scopes = ["全部", "全局", "编辑", "导航", "模拟", "资源", "视口", "布局", "专业工作台", "XYR", "XYV"];
        for (int i = 0; i < scopes.Length; i++)
            list.Items.Add(new ListBoxItem { Content = labels[i], Tag = scopes[i], Margin = new Thickness(0,2),
                Padding = new Thickness(10,6), Foreground = EditorTheme.TextMain });
        list.SelectedIndex = 0;
        return list;
    }

    private static Control Sidebar(ListBox scope) => new Border
    {
        Background = EditorTheme.PanelHeaderBg, BorderBrush = EditorTheme.Border,
        BorderThickness = new Thickness(0,0,1,0), Padding = new Thickness(12,16),
        Child = new StackPanel { Spacing = 8, Children = { Header("快捷键分类"), scope } }
    };

    private static TextBlock Header(string text) => new()
    {
        Text = text, FontSize = 12, FontWeight = FontWeight.Medium, Foreground = EditorTheme.TextSub
    };

    private static Border FrameRow(Grid row, int index) => new()
    {
        Background = index < 0 ? EditorTheme.PanelHeaderBg : index % 2 == 0 ? EditorTheme.PanelBg : EditorTheme.ViewportBg,
        BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,0,0,index < 0 ? 1 : 0),
        Padding = new Thickness(10,3), CornerRadius = new CornerRadius(4), Child = row
    };

    private static Button RestoreButton()
    {
        var button = new Button { Width = 32, Background = EditorTheme.TabIdle, Foreground = EditorTheme.TextSub };
        EditorControlStyles.ApplyButton(button);
        button.Content = new Avalonia.Controls.Shapes.Path { Data = EditorSvgGeometry.Parse("M13 5A6 6 0 1 0 14 10 M9 5H14V1"),
            Width = 14, Height = 14, Stretch = Stretch.Uniform, Stroke = EditorTheme.TextSub,
            StrokeThickness = 1.4, StrokeLineCap = PenLineCap.Round, IsHitTestVisible = false };
        Avalonia.Automation.AutomationProperties.SetName(button, "恢复默认快捷键");
        return button;
    }
}