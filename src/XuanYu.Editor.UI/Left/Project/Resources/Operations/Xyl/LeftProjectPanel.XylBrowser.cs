using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    internal void OpenXylBrowserResource(ProjectFileNode node)
    {
        if (ProjectXylCatalog.IsXyl(node.Kind) && CanOpenToolResource(node) && File.Exists(node.Path))
            ToolResourceOpenRequested?.Invoke(node.Path);
    }
}