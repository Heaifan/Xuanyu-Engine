using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    public event Action? HistoryChanged;
    public bool CanRunHistory(bool redo) => !_animationMode &&
        (redo ? _redo.IsEnabled : _undo.IsEnabled);

    public void RunHistory(bool redo) => Run(() =>
    {
        if (!CanRunHistory(redo)) return;
        _canvas.SetTool(XyvTool.Select);
        if (SourceDirty) RefreshSourcePreview();
        if (!redo && SourceDirty && _sourceError is not null) { DiscardSource(); return; }
        PrepareEdit();
        if (redo) _document.Redo(); else _document.Undo();
        Refresh(-1);
    });
}