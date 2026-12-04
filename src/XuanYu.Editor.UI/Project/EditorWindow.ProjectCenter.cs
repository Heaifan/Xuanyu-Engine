using Avalonia.Controls;
using XuanYu.Editor.Pages;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    private Control BuildProjectCenter(Control viewport)
    {
        _topBar.BindProject(_leftPanel.ProjectPanel);
        var center = new ProjectWorkspaceCenter(_wb, _leftPanel.ProjectPanel);
        var host = new Grid { Children = { viewport, center } };
        void Refresh()
        {
            bool isProject = _wb.CurrentId == PageId.Project;
            center.IsVisible = isProject;
            viewport.IsVisible = !isProject;
        }
        _wb.Changed += Refresh;
        Refresh();
        return host;
    }
    internal LeftProjectPanel ProjectCommands => _leftPanel.ProjectPanel;

    private ProjectWorkspaceInspector _projectInspector = null!;

    private Control BuildProjectRight()
    {
        _projectInspector = new ProjectWorkspaceInspector(_wb, ProjectCommands);
        var host = new Grid { Children = { _rightHost, _projectInspector } };
        RefreshResourceInspector(); return host;
    }

    private void RefreshResourceInspector()
    {
        bool resources = _wb.CurrentId == PageId.Project ||
            (_wb.CurrentId != PageId.Tools && _wb.Project.Current is not null && _resourceInspectorActive);
        _projectInspector.IsVisible = resources;
        _rightHost.Opacity = resources ? 0 : 1;
        _rightHost.IsHitTestVisible = !resources;
    }
}