using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class ProjectWorkspaceCenter
{
    private Control Startup()
    {
        var panel = new StackPanel { Spacing = 8, MaxWidth = 460,
            HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Center };
        panel.Children.Add(EditorBrand.CreateImage(64));
        panel.Children.Add(Heading("玄域引擎", 24));
        panel.Children.Add(new TextBlock { Text = "XuanYu Engine  /  PROJECT", FontSize = 11, Foreground = EditorTheme.TextSub, HorizontalAlignment = HorizontalAlignment.Center });
        var actions = new Grid { ColumnDefinitions = new("*,8,*,8,*"), Margin = new Thickness(0, 12, 0, 12) };
        var create = StartButton("新建项目", "M2 4H6L8 6H14V14H2Z M8 8V12 M6 10H10", _commands.NewProjectAsync);
        var open = StartButton("打开项目", "M1 5H6L8 7H15L12 14H1Z M1 5V2H7L9 5H14", _commands.OpenProjectAsync);
        var scene = StartButton("打开场景", "M2 5L8 2L14 5L8 8Z M2 8L8 11L14 8 M2 11L8 14L14 11", _commands.OpenSceneAsync);
        actions.Children.Add(create); Grid.SetColumn(open, 2); actions.Children.Add(open);
        Grid.SetColumn(scene, 4); actions.Children.Add(scene);
        panel.Children.Add(actions);
        panel.Children.Add(new Border { Height = 1, Background = EditorTheme.Border });
        panel.Children.Add(new TextBlock { Text = "最近项目", FontWeight = FontWeight.SemiBold });
        if (_commands.Recent.Count == 0) panel.Children.Add(Detail("暂无最近项目"));
        foreach (RecentProject project in _commands.Recent) panel.Children.Add(RecentButton(project));
        return panel;
    }

    private static Button StartButton(string label, string geometry, Func<Task> action)
    {
        var icon = new Avalonia.Controls.Shapes.Path { Data = EditorSvgGeometry.Parse(geometry),
            Width = 16, Height = 16, Stretch = Stretch.Uniform, Stroke = EditorTheme.TextMain,
            StrokeThickness = 1.3, HorizontalAlignment = HorizontalAlignment.Center };
        var caption = new TextBlock { Text = label, HorizontalAlignment = HorizontalAlignment.Center };
        var button = new Button { Content = new StackPanel { Spacing = 2, Children = { icon, caption } } };
        EditorControlStyles.ApplyButton(button);
        button.Height = 48;
        button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.Click += async (_, _) => await action();
        return button;
    }

    private Button RecentButton(RecentProject project)
    {
        var caption = new StackPanel { Spacing = 3,
            Children = { new TextBlock { Text = project.Name, FontWeight = FontWeight.SemiBold },
                Detail(project.RootPath) } };
        var row = new Grid { ColumnDefinitions = new("24,*,16") };
        row.Children.Add(LeftSvgIcon.Create("Nodes/folder"));
        Grid.SetColumn(caption, 1); row.Children.Add(caption);
        var arrow = LeftSvgIcon.Create("Controls/chevron-right", 12);
        Grid.SetColumn(arrow, 2); row.Children.Add(arrow);
        var button = new Button { Content = row };
        EditorControlStyles.ApplyButton(button);
        button.Height = double.NaN;
        button.MinHeight = 42;
        button.Padding = new Thickness(8, 6);
        button.HorizontalAlignment = button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        ToolTip.SetTip(button, project.RootPath);
        button.Click += async (_, _) => await _commands.OpenRecentAsync(project.RootPath);
        _commands.BindRecentMenu(button, project);
        return button;
    }
}