using Avalonia.Controls;
using XuanYu.Editor.Pages;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    private Control BuildProjectCenter(Control viewport)
    {
        _topBar.BindProject(_leftPanel.ProjectPanel);
        _topBar.BindProjectGraphics(_leftPanel.ProjectPanel, CreateProjectSymbol, NavigateProfessionalTool);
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

    private void CreateProjectSymbol(SymbolDocumentKind kind, string folder)
    {
        if (_wb.IsSimulating) { _wb.Log.Write("[XYA/新建] 请先停止模拟。"); return; }
        _wb.SwitchTo(PageId.Tools);
        _xyv.CreateProjectSymbol(kind, folder);
    }

    private void NavigateProfessionalTool(int mode)
    {
        if (mode == 1)
        {
            if (_wb.CurrentId != PageId.Project) _wb.Log.Write("[XYA/导航] 切换至项目工作域。");
            _wb.SwitchTo(PageId.Project); return;
        }
        if (mode == 2) { OpenWorldEntityView(); return; }
        if (mode == 3) { OpenSimulationLabView(); return; }
        if (mode == 4) { OpenWorkflowView(); return; }
        _wb.SwitchTo(PageId.Tools);
        _xyv.SelectToolWorkspace(mode);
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