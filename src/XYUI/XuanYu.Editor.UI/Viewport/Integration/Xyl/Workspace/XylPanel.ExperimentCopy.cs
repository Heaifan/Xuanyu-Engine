using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private XylMathPanel? _experimentModelCopy;
    private XylObjectPanel? _experimentObjectCopy;
    private Action? _cancelExperimentCopy;
    private bool GuardExperimentCopy()
    {
        if (_cancelExperimentCopy is null) return false;
        Status("正在编辑实验副本，请先应用并返回或取消并返回。");
        return true;
    }
    private void ShowExperimentModelCopy(XylMathPanel editor, Action cancel)
    {
        CaptureWorkspaceWidths();
        _experimentModelCopy = editor; _cancelExperimentCopy = cancel;
        _mode = 1;
        var caption = Label("实验模型副本"); caption.Foreground = XylExperimentPalette.Model.Accent;
        caption.VerticalAlignment = VerticalAlignment.Center;
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs,
            Children = { caption, Command("应用并返回", editor.ApplyExperimentCopy), Command("取消并返回", cancel),
                EditorContainerLayout.Divider(), editor.Toolbar } };
        _workspace.Content = editor; _workspaceTools.Content = tools;
        for (int i = 0; i < _tabs.Length; i++) TopToolRow.Paint(_tabs[i], i == 1);
        UpdateWorkspaceColumns();
        Status("实验模型副本 · Ctrl+S 应用并返回 · 原始模型不变");
    }
    private void ShowExperimentObjectCopy(XylObjectPanel editor, Action cancel)
    {
        CaptureWorkspaceWidths();
        editor.LeftWidth = _objectPanel.LeftWidth;
        _experimentObjectCopy = editor; _cancelExperimentCopy = cancel; _mode = 0;
        editor.BeforeViewChanged = CaptureWorkspaceWidths;
        editor.ViewChanged = UpdateWorkspaceColumns;
        var caption = Label("实验对象副本"); caption.Foreground = XylExperimentPalette.Object.Accent;
        caption.VerticalAlignment = VerticalAlignment.Center;
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs,
            Children = { caption, Command("应用并返回", editor.ApplyExperimentCopy), Command("取消并返回", cancel),
                EditorContainerLayout.Divider(), editor.Toolbar } };
        _workspace.Content = editor; _workspaceTools.Content = tools;
        for (int i = 0; i < _tabs.Length; i++) TopToolRow.Paint(_tabs[i], i == 0);
        UpdateWorkspaceColumns(); Status("实验对象副本 · Ctrl+S 应用并返回 · 原始对象不变");
    }
    private void ReturnFromExperimentCopy()
    {
        CaptureWorkspaceWidths();
        _experimentModelCopy = null; _experimentObjectCopy = null; _cancelExperimentCopy = null;
        SwitchWorkspace(2, capture: false);
    }
}