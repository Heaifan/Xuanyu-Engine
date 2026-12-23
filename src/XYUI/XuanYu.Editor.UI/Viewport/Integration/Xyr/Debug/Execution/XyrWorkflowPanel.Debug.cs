using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private Guid? _debugLocation;

    private Button BuildBreakpointMarker(Guid id) => EditorBreakpointMarker.CreateButton(
        _active.Breakpoints.Contains(id), _debugLocation == id, () => Run(() => ToggleBreakpoint(id)));

    private static bool IsMarkerSource(object? source, Button marker) => source is Visual visual &&
        visual.GetSelfAndVisualAncestors().Contains(marker);

    private void HandleBreakpointKey(object? sender, KeyEventArgs e)
    {
        if (ShortcutBlocked(e) || !MatchesShortcut("xyr.breakpoint", e)) return;
        e.Handled = true;
        Run(() => { if (_selected is Guid id) ToggleBreakpoint(id); else Notice("请先选择指令。"); });
    }

    private void ToggleBreakpoint(Guid id)
    {
        FlushInline(); RequireSourceClean();
        if (!_draft.Has(id)) { Notice("当前指令已不存在。"); return; }
        var instruction = _registry.Get(_draft.Find(id).Step.InstructionId);
        bool added = _active.Breakpoints.Add(id);
        if (!added) _active.Breakpoints.Remove(id);
        RefreshRows();
        int count = _active.Breakpoints.Count(_draft.Has);
        Notice($"{(added ? "设置" : "取消")}断点：{instruction.DisplayName}；当前机制 {count} 个断点。");
    }

    private void SetDebugLocation(Guid? id)
    {
        if (_debugLocation == id) return;
        _debugLocation = id; RefreshRows();
    }

    private async void StartDebug()
    {
        DebugPane? pane = null;
        try
        {
            RequireDiagnosticIdle();
            pane = OpenDiagnostics(true);
            await pane.RunAsync();
        }
        catch (Exception error)
        {
            if (pane is not null && !IsCurrentDiagnostic(pane)) return;
            ClearDiagnostics(); Notice("调试失败：" + error.Message);
        }
    }

    private void LocateTraceStep(Guid id)
    {
        ShowRight(1); RevealWorkflowStep(id); LocateSource();
        Notice($"已定位指令及 JSON：{id}");
    }
}