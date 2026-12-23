using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Input;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private readonly XylCompositePanel _compositePanel;
    private bool _compositeActive;

    private void OpenComposite(string path)
    {
        ConfirmModelSwitch(() => { _compositePanel.Open(path); EnterComposite(); });
    }
    private void EnterComposite()
    {
        _modelSession.New(XylEditDocument.Blank()); _modelSelection = null; Refresh(true);
        _mathPanel.New(); _mathActive = false; _compositeActive = true; SwitchWorkspace(1);
    }
    private void LeaveComposite()
    {
        if (!_compositeActive) return;
        _compositePanel.New(); _compositeActive = false;
    }
    private void OnKeys(object? sender, KeyEventArgs e)
    {
        if (e.Handled) return;
        bool save = IsSaveShortcut(e);
        if (!save && (ShortcutBlocked(e) || _browser?.IsKeyboardFocusWithin == true)) return;
        if (_mode == 2)
        {
            if (save) { e.Handled = true; Experiment.SaveExperiment(false); }
            else if (MatchesShortcut("edit.undo", e) || IsRedoShortcut(e))
            { e.Handled = true; Experiment.ExperimentHistory(IsRedoShortcut(e)); }
            return;
        }
        if (_mode != 1) return;
        if (_experimentModelCopy is { } copy) { copy.HandleKeys(e); return; }
        if (_mathActive) { _mathPanel.HandleKeys(e); return; }
        if (_compositeActive) { _compositePanel.HandleKeys(e); return; }
        if (save) { e.Handled = true; Run(() => SaveModel(false)); }
        else if (MatchesShortcut("edit.undo", e) || IsRedoShortcut(e))
        { e.Handled = true; Run(() => History(IsRedoShortcut(e))); }
    }
}