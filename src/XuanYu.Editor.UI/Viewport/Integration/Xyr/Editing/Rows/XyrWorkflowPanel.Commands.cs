using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private Control BuildToolbar()
    {
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        Button Tool(string label, string path, Action action)
        {
            var button = new Button(); ConfigureWorkflowTool(button, label, path);
            button.Click += (_, _) => Run(() => { FlushInline(); if (label != "新建") RequireSourceClean(); action(); }); tools.Children.Add(button); return button;
        }
        Tool("新建", "M3 2H10L14 6V14H3Z M8 7V12 M5 9.5H11", NewAsset);
        Tool("保存", "M2 2H12L14 4V14H2Z M5 2V6H11V2 M5 14V9H11V14", SaveDraft);
        Tool("另存", "M2 2H12L14 4V14H2Z M5 2V6H11V2 M5 11H11 M8 8V14", SaveAsDraft);
        Tool("清空草稿", "M3 4H13 M6 4V2H10V4 M4 4L5 14H11L12 4", () => Change(_draft.Clear));
        tools.Children.Add(EditorContainerLayout.Divider());
        Tool("撤销", "M6 2L1 7L6 12 M1 7H10Q15 7 15 13", UndoDraft);
        Tool("重做", "M10 2L15 7L10 12 M15 7H6Q1 7 1 13", RedoDraft);
        Tool("复制", "M2 2H10V10H2Z M6 6H14V14H6Z", CopySelected);
        Tool("粘贴", "M4 3H12V14H4Z M6 2H10V5H6Z", Paste);
        Tool("删除", "M3 4H13 M6 4V2H10V4 M4 4L5 14H11L12 4", DeleteSelected);
        tools.Children.Add(EditorContainerLayout.Divider());
        Tool("检查", "M3 3H13V13H3Z M5 8L7 10L11 6", () =>
        { XyrWorkflowCompiler.Compile(_draft.Steps, _registry); Notice("流程结构与表达式语法检查通过（未运行）。"); });
        return tools;
    }
    internal void RunDiagnosticPreview() => Run(() => { FlushInline(); RequireSourceClean(); RunDraft(); });
    internal void RunDiagnosticDebug() => Run(() => { FlushInline(); RequireSourceClean(); StartDebug(); });

    private void UndoDraft()
    { if (_draft.CanUndo) Change(_draft.Undo); else Notice("没有可撤销的操作。"); }
    private void RedoDraft()
    { if (_draft.CanRedo) Change(_draft.Redo); else Notice("没有可重做的操作。"); }
    private XyrWorkflowSlot Target()
    {
        if (_insertion is { } target) return target;
        if (_selected is Guid id && _draft.Has(id))
        { var slot = _draft.Find(id).Slot; return slot with { Index = slot.Index + 1 }; }
        return XyrWorkflowSlot.Root(_draft.Steps.Count);
    }
    private void Insert(XyrWorkflowInstruction instruction, XyrWorkflowSlot slot)
    {
        RequireSourceClean();
        _selected = _draft.InsertWithMatchingInputs(slot, instruction, _registry).Id;
        _insertion = null; RefreshEditor(); Notice("已添加：" + instruction.DisplayName);
    }
    private void CopySelected()
    {
        if (_selected is not Guid id) { Notice("请先选择指令。"); return; }
        _clipboard = _draft.Find(id).Step; Notice("已复制指令及其子分支。");
    }
    private void Paste()
    {
        if (_clipboard is null) { Notice("尚未复制指令。"); return; }
        _selected = _draft.Paste(_clipboard, Target()).Id; _insertion = null; RefreshEditor(); Notice("已粘贴指令。");
    }
    private void DeleteSelected()
    {
        if (_selected is not Guid id) { Notice("请先选择指令。"); return; }
        Change(() => _draft.Delete(id)); Notice("已删除指令（可撤销）。");
    }
    private void Change(Action action) { action(); _insertion = null; RefreshEditor(); }
    private void HandleKeys(object? sender, KeyEventArgs e)
    {
        if (ShortcutBlocked(e)) return;
        if (MatchesShortcut("edit.search", e)) { _search.Focus(); _search.SelectAll(); e.Handled = true; return; }
        Action? action = null;
        if (MatchesShortcut("edit.delete", e)) action = DeleteSelected;
        else if (MatchesShortcut("edit.copy", e)) action = CopySelected;
        else if (MatchesShortcut("edit.paste", e)) action = Paste;
        else if (MatchesShortcut("edit.undo", e)) action = UndoDraft;
        else if (IsRedoShortcut(e)) action = RedoDraft;
        if (action is null) return;
        Run(() => { RequireSourceClean(); action(); }); e.Handled = true;
    }
}