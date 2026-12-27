using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI.Right;

public partial class RightWorkspacePanel
{
    private Border CreateHeader()
    {
        var heading = WorkspacePanelHeader.Create("属性检查器");
        var title = heading.Child!;
        var actions = new Grid { ColumnDefinitions = new("*,Auto,Auto"), ColumnSpacing = 4 };
        heading.Child = null;
        actions.Children.Add(title);
        var expand = CreateFoldAction("全部展开", true);
        var collapse = CreateFoldAction("全部折叠", false);
        Grid.SetColumn(expand, 1); Grid.SetColumn(collapse, 2);
        actions.Children.Add(expand); actions.Children.Add(collapse);
        heading.Child = actions;
        return heading;
    }

    private Button CreateFoldAction(string title, bool expanded)
    {
        var button = new Button { Content = title };
        EditorControlStyles.ApplyButton(button);
        button.Click += (_, _) =>
        {
            foreach (var group in _body.Children.OfType<RightPropertyGroup>())
                group.SetExpanded(expanded);
        };
        return button;
    }
}
