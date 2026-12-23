using Avalonia.Controls;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftWorkspacePanel
{
    private void ShowResourceDock(PageId page, bool externalDock, bool resourceOnly)
    {
        if (externalDock)
        {
            _projectPanel!.SetWorldTree(false);
            ReleaseResourceDock();
            return;
        }
        var scope = resourceOnly && page == PageId.Simulation
            ? ProjectResourceScope.Workflow : ProjectWorkspaceScope.ForPage(page);
        Control? detail = scope switch
        {
            ProjectResourceScope.Terrain => _terrainPanel,
            ProjectResourceScope.Simulation => RuntimeTree,
            ProjectResourceScope.World when _workbench.IsSimulating => RuntimeTree,
            _ => null
        };
        if (detail is not null && ReferenceEquals(_scroll.Content, detail)) _scroll.Content = null;
        _dock.SetDetail(detail);
        _dock.SetWorkspace(scope, _workbench.IsSimulating);
        if (!ReferenceEquals(Child, _dock)) Child = _dock;
    }
}
