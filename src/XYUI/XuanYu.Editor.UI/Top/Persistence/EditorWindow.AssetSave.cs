using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.Pages;
using XuanYu.Editor.UI.Top.Persistence;
using XuanYu.Editor.UI.Top.Shortcuts;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    internal bool CanSaveCurrentAsset => _wb.Project.Current is not null &&
        (IsWorkflowView || IsSimulationLabView || IsWorldEntityView ||
         (_wb.CurrentId == PageId.Tools && _xyv.IsVectorTool) ||
         (_wb.CurrentId == PageId.World && !_wb.IsSimulating));

    internal Task SaveCurrentAssetAsync(SceneFileCommands commands)
    {
        if (!CanSaveCurrentAsset) return Task.CompletedTask;
        if (IsWorldEntityView && _worldEntityHost.Content is XysPanel xys) return xys.SaveCurrentAssetAsync();
        if (IsSimulationLabView && _simulationLabHost.Content is XylPanel xyl) xyl.SaveCurrentAsset();
        else if (IsWorkflowView && _workflowHost.Content is XyrWorkflowPanel xyr) xyr.SaveAsset();
        else if (_wb.CurrentId == PageId.Tools) _xyv.SaveCurrentAsset();
        else if (_wb.CurrentId == PageId.World && !IsWorldEntityView) return commands.SaveAsync();
        return Task.CompletedTask;
    }

    private bool TrySaveAllShortcut(KeyEventArgs e)
    {
        if (e.Handled || !MatchesShortcut("asset.saveAll", e) ||
            (IsShortcutTextInput(e) && !e.KeyModifiers.HasFlag(KeyModifiers.Control) && !e.KeyModifiers.HasFlag(KeyModifiers.Alt))) return false;
        e.Handled = true;
        if (_wb.Project.Current is not null && !_wb.IsSimulating) _ = SaveAllAssetsAsync();
        return true;
    }

    internal Task SaveAllAssetsAsync()
    {
        if (_wb.Project.Current is null || _wb.IsSimulating) return Task.CompletedTask;
        var issues = new List<string>();
        void Attempt(string label, Action action)
        {
            try { action(); }
            catch (Exception error) { issues.Add(label + "：" + error.Message); }
        }
        if (_wb.ProjectSceneDirty)
            Attempt("世界场景", _wb.SaveProjectScene);
        if (_worldEntityHost.Content is XysPanel xys)
            Attempt("XYS", () => xys.SaveBoundAsset(issues));
        Attempt("XYV", () => _xyv.SaveBoundAssets(issues, Attempt));
        if (_simulationLabHost.Content is XylPanel xyl)
            Attempt("XYL", () => xyl.SaveBoundAssets(issues, Attempt));
        if (_workflowHost.Content is XyrWorkflowPanel xyr)
            Attempt("XYR", () => xyr.SaveBoundAssets(issues, Attempt));
        if (issues.Count == 0) _wb.Log.Write("[保存全部] 已处理全部已绑定编辑资产；无待处理草稿。");
        else
        {
            _wb.Log.Write("[保存全部] 部分完成；以下内容未确认保存，请处理后重试：");
            foreach (string issue in issues) _wb.Log.Write("[保存全部] " + issue);
        }
        return Task.CompletedTask;
    }
}