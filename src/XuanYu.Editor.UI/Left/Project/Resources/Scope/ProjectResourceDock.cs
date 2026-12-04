using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Controls.Primitives;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed class ProjectResourceDock : Border
{
    private readonly LeftProjectPanel _commands;
    private readonly TextBlock _title = WorkspacePanelHeader.CreateLabel("\u9879\u76EE\u8D44\u6E90\u7BA1\u7406\u5668");
    private readonly StackPanel _tools = new() { Spacing = 3, Margin = new Thickness(4, 2) };
    private readonly ComboBox _range = new() { ItemsSource = new[] { "\u5F53\u524D\u5DE5\u4F5C\u533A", "\u5168\u90E8\u8D44\u6E90" }, SelectedIndex = 0 };
    private ProjectResourceScope _scope;

    public ProjectResourceDock(LeftProjectPanel commands)
    {
        _commands = commands;
        Background = EditorTheme.PanelBg;
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3 };
        Add(buttons, "\u65B0\u5EFA\u6587\u4EF6\u5939", "M1 4 H6 L8 6 H15 V14 H1 Z M8 8 V12 M6 10 H10", commands.NewFolderAsync);
        Add(buttons, "\u65B0\u5EFA\u6587\u4EF6", "M4 1 H10 L14 5 V15 H4 Z M10 1 V5 H14 M9 7 V13 M6 10 H12", commands.NewResourceAsync);
        Add(buttons, "\u5BFC\u5165\u8D44\u6E90", "M2 9 V15 H14 V9 M8 1 V11 M4 7 L8 11 12 7", commands.ImportResourcesAsync);
        Add(buttons, "\u5237\u65B0\u8D44\u6E90", "M13 6 A5 5 0 1 0 13 11 M13 2 V6 H9", commands.RefreshProjectAsync);
        _range.HorizontalAlignment = HorizontalAlignment.Stretch;
        _range.SelectionChanged += (_, _) => ApplyScope();
        commands.RevealAllRequested += () => _range.SelectedIndex = 1;
        _tools.Children.Add(buttons); _tools.Children.Add(_range);
        var grid = new Grid { RowDefinitions = new("Auto,Auto,*") };
        grid.Children.Add(WorkspacePanelHeader.Create(_title));
        Grid.SetRow(_tools, 1); grid.Children.Add(_tools);
        var scroll = new ScrollViewer { Content = commands, Padding = new Thickness(4, 0, 6, 0),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Grid.SetRow(scroll, 2); grid.Children.Add(scroll); Child = grid;
    }

    internal void SetWorkspace(ProjectResourceScope scope, string title, bool projectPage)
    {
        bool changed = _scope != scope;
        _scope = scope; _title.Text = title; _tools.IsVisible = !projectPage;
        if (changed) _range.SelectedIndex = 0;
        ApplyScope();
    }

    private void ApplyScope() => _commands.SetScope(_range.SelectedIndex == 1 ? ProjectResourceScope.All : _scope);

    private static void Add(Panel row, string label, string icon, Func<Task> action)
    {
        var button = new Button(); EditorToolStyles.Configure(button, label, icon);
        button.Width = 28; button.Padding = new Thickness(0);
        ((StackPanel)button.Content!).Children[1].IsVisible = false;
        button.Click += async (_, _) => await action(); row.Children.Add(button);
    }
}