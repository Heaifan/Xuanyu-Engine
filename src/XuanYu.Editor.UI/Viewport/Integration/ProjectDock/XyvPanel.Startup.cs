using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    internal void ShowProjectStartup(LeftProjectPanel commands)
    {
        var body = new StackPanel { Spacing = 10, Width = 420 };
        var logo = EditorBrand.CreateImage(58);
        logo.HorizontalAlignment = HorizontalAlignment.Center; body.Children.Add(logo);
        body.Children.Add(new TextBlock { Text = "玄域引擎 · 工具工作区", FontSize = 23,
            FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Center });
        body.Children.Add(StartupNote("当前未打开项目，请新建或打开项目以开始编辑。"));
        var actions = new Grid { ColumnDefinitions = new("*,8,*,8,*") };
        var create = StartupButton("新建项目", "M2 4H6L8 6H14V14H2Z M8 8V12 M6 10H10", commands.NewProjectAsync);
        var open = StartupButton("打开项目", "M1 5H6L8 7H15L12 14H1Z M1 5V2H7L9 5H14", commands.OpenProjectAsync);
        var scene = StartupButton("打开场景", "M2 5L8 2L14 5L8 8Z M2 8L8 11L14 8 M2 11L8 14L14 11", () => commands.OpenSceneAsync());
        TopToolRow.Paint(create, true); Place(actions, create, 0); Place(actions, open, 0, 2); Place(actions, scene, 0, 4);
        body.Children.Add(actions);
        body.Children.Add(new Border { Height = 1, Background = EditorTheme.Border });
        body.Children.Add(new TextBlock { Text = "最近项目", FontWeight = FontWeight.SemiBold });
        var recent = new StackPanel { Spacing = 4 };
        if (commands.Recent.Count == 0) recent.Children.Add(StartupNote("暂无最近项目"));
        foreach (var project in commands.Recent)
        {
            var button = new Button { Content = new StackPanel { Spacing = 2, Children = {
                new TextBlock { Text = project.Name, FontWeight = FontWeight.SemiBold },
                new TextBlock { Text = project.RootPath, TextTrimming = TextTrimming.CharacterEllipsis,
                    FontSize = 11, Foreground = EditorTheme.TextSub } } } };
            EditorControlStyles.ApplyButton(button);
            button.Height = double.NaN; button.MinHeight = 42;
            button.HorizontalAlignment = button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            ToolTip.SetTip(button, project.RootPath);
            button.Click += async (_, _) => await commands.OpenRecentAsync(project.RootPath);
            commands.BindRecentMenu(button, project);
            recent.Children.Add(button);
        }
        body.Children.Add(new ScrollViewer { Content = recent, MaxHeight = 176,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        body.Children.Add(StartupNote("所有专业工具共享当前项目资源。"));
        var card = new Border { Child = body, Padding = new Thickness(24),
            Background = EditorTheme.PanelBg, BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1),
            CornerRadius = EditorControlStyles.Radius, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16) };
        Child = new ScrollViewer { Content = card, HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }

    private static TextBlock StartupNote(string text) => new() { Text = text, FontSize = 12,
        Foreground = EditorTheme.TextSub, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap };

    private static Button StartupButton(string label, string geometry, Func<Task> action)
    {
        var button = new Button(); EditorToolStyles.Configure(button, label, geometry);
        button.Height = 42; button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.Click += async (_, _) => await action(); return button;
    }
}