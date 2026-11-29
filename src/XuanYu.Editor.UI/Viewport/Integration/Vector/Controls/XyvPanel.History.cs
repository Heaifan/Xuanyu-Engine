using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    public event Action? HistoryChanged;
    public bool CanRunHistory(bool redo) => redo ? _redo.IsEnabled : _undo.IsEnabled;

    public void RunHistory(bool redo) => Run(() =>
    {
        if (!CanRunHistory(redo)) return;
        if (_animationMode) PauseAnimation();
        _canvas.SetTool(XyvTool.Select);
        if (SourceDirty) RefreshSourcePreview();
        if (!redo && SourceDirty && _sourceError is not null) { DiscardSource(); return; }
        PrepareSourceEdit();
        if (redo) _document.Redo(); else _document.Undo();
        Refresh(-1); if (_animationMode) EnterAnimation(false);
    });
}