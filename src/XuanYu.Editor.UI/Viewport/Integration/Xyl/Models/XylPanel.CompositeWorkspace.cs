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
        if ((e.KeyModifiers & KeyModifiers.Control) == 0) return;
        if (_mode == 2 && e.Key == Key.S)
        { e.Handled = true; Experiment.SaveExperiment((e.KeyModifiers & KeyModifiers.Shift) != 0); return; }
        if (_mode != 1) return;
        if (_experimentModelCopy is { } copy) { copy.HandleKeys(e); return; }
        if (_mathActive) { _mathPanel.HandleKeys(e); return; }
        if (_compositeActive) { _compositePanel.HandleKeys(e); return; }
        if (e.Key == Key.S) { e.Handled = true; Run(() => SaveModel((e.KeyModifiers & KeyModifiers.Shift) != 0)); }
        else if (e.Key == Key.Z) { e.Handled = true; Run(() => History((e.KeyModifiers & KeyModifiers.Shift) != 0)); }
        else if (e.Key == Key.Y) { e.Handled = true; Run(() => History(true)); }
    }
}