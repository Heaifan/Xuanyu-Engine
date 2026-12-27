using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI.Right;

public class RightWorkspacePanel : Border
{
    private readonly StackPanel _body = EditorInspectorStyles.CreateBody();
    private readonly Dictionary<string, bool> _expanded = [];
    private readonly Func<string, int, Control>? _iconFactory;
    private readonly RightInspectorTabs? _entityTabs;
    public RightWorkspacePanel(Func<string, int, Control>? iconFactory = null, bool entityTabs = false)
    {
        _iconFactory = iconFactory;
        Background = EditorTheme.PanelBg;
        BorderBrush = EditorTheme.Border;
        BorderThickness = new Thickness(1);
        CornerRadius = EditorControlStyles.Radius;
        var heading = CreateHeader();
        var scroll = EditorInspectorStyles.Scroll(_body);
        var root = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(heading, Dock.Top);
        root.Children.Add(heading);
        if (entityTabs) _entityTabs = new RightInspectorTabs(scroll);
        root.Children.Add(_entityTabs is null ? scroll : _entityTabs);
        Child = root;
        Show(null);
    }
    public void Show(RightInspectorSnapshot? snapshot,
        Action<bool>? setVisible = null, Control? transformEditor = null,
        RightPropertyGroup? beforeDisplay = null, Control? displayEditor = null,
        Control? entityEditor = null)
    {
        _body.Children.Clear();
        _body.Spacing = 0;
        if (snapshot is null)
        {
            _entityTabs?.SetContent(null, EditorInspectorStyles.Empty());
            _body.Children.Add(EditorInspectorStyles.Empty());
            return;
        }
        var header = new RightObjectHeader(snapshot, _iconFactory);
        if (_entityTabs is null) AddBody(header);
        else _entityTabs.SetContent(header, entityEditor ?? EditorInspectorStyles.Empty("此实体没有 XYS 组件"));
        if (displayEditor is not null) AddDisplay(snapshot, setVisible, displayEditor);
        if (transformEditor is not null)
            AddBody(transformEditor);
        foreach (var section in snapshot.Sections)
        {
            var group = CreateGroup(section.Title);
            foreach (var field in section.Fields)
                group.AddText(field.Name, field.Value);
            AddBody(group);
        }
        if (beforeDisplay is not null) AddBody(beforeDisplay);
        if (displayEditor is null) AddDisplay(snapshot, setVisible, null);
    }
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
    private void AddBody(Control control)
    {
        if (control is RightPropertyGroup group)
            group.Margin = new Thickness(EditorSpacing.InspectorPadding, EditorInspectorStyles.GroupGap / 2);
        _body.Children.Add(control);
    }

    protected void ShowBasicProperties() => _entityTabs?.SelectBasic();
    private void AddDisplay(RightInspectorSnapshot snapshot, Action<bool>? setVisible, Control? editor)
    {
        if (snapshot.Visible is not bool visible || setVisible is null) return;
        var display = CreateGroup("显示设置");
        display.AddVisibility(visible, setVisible);
        if (editor is not null) display.AddControl(editor);
        AddBody(display);
    }
    protected RightPropertyGroup CreateGroup(string title)
    {
        var group = new RightPropertyGroup(title, _iconFactory);
        if (_expanded.TryGetValue(title, out bool expanded))
            group.SetExpanded(expanded);
        group.ExpandedChanged += value => _expanded[title] = value;
        return group;
    }
}