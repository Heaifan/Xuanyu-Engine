using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    private bool TryOpenXysAsset(string path)
    {
        if (ProjectResourceTypes.Classify(Path.GetFileName(path), false) != ProjectResourceKind.XysAsset) return false;
        if (_wb.IsSimulating || _wb.Project.Current is null)
        { _wb.Log.Write("[XYS/导航] 请先打开项目并停止模拟。"); return true; }
        OpenWorldEntityView();
        if (_worldEntityHost.Content is XysPanel panel)
            panel.OpenIndependentAsset(path, ProjectCommands);
        return true;
    }

    private bool HasXysIndependentPendingEdits() =>
        _worldEntityHost.Content is XysPanel panel && panel.HasIndependentPendingEdits;
}