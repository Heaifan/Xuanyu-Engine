using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly Button _focusVector = new();
    private bool _vectorFocusEnabled;
    private Guid[] _soloLayers = [];
    private XyvDocument? _focusDocument;
    private readonly Button _soloVector = new() { Content = "隔离" };
    private Button? _soloLayerButton;
    private void ConfigureVectorFocus(Panel bar)
    {
        ConfigureTopButton(_focusVector, "聚焦", "M1 5 V1 H5 M11 1 H15 V5 M15 11 V15 H11 M5 15 H1 V11 M5 5 H11 V11 H5 Z");
        _focusVector.Click += (_, _) => { _vectorFocusEnabled = !_vectorFocusEnabled; ApplyLayerFocus(); };
        bar.Children.Add(_focusVector);
        ConfigureTopButton(_soloVector, "隔离", "M1 8 Q8 0 15 8 Q8 16 1 8 Z M6 6 H10 V10 H6 Z");
        ToolTip.SetTip(_soloVector, "隔离选中图层 / 恢复（小键盘 /）");
        _soloVector.Click += (_, _) => ToggleLayerSolo(); bar.Children.Add(_soloVector);
        _canvas.KeyDown += (_, e) => { if (!ShortcutBlocked(e) && MatchesShortcut("xyv.solo", e)) { ToggleLayerSolo(); e.Handled = true; } };
    }
    private void ToggleLayerSolo()
    {
        _soloLayers = _soloLayers.Length > 0 ? [] : _layers.SelectedIds;
        ApplyLayerFocus();
    }
    private void ApplyLayerFocus()
    {
        if (!ReferenceEquals(_focusDocument, _document)) { _soloLayers = []; _focusDocument = _document; }
        _soloLayers = _soloLayers.Where(id => _document.IndexOf(id) >= 0).ToArray();
        bool solo = _soloLayers.Length > 0;
        TopToolRow.Paint(_soloVector, solo);
        if (_soloLayerButton is not null) TopToolRow.Paint(_soloLayerButton, solo);
        TopToolRow.Paint(_focusVector, _vectorFocusEnabled);
        TopToolRow.Paint(_focusAnimation, _animationFocusEnabled);
        bool focus = _animationMode ? _animationFocusEnabled : _vectorFocusEnabled;
        var indices = solo ? _soloLayers.Select(_document.IndexOf).ToArray() : focus ? _layers.SelectedIndices.ToArray() : [];
        _canvas.SetLayerFocus(indices, solo ? 0 : .25);
    }
    private void ToggleLayerRow(Guid id)
    {
        PrepareSourceEdit(); int index = _document.IndexOf(id);
        if (index < 0) return;
        CommitLayerManagement(_layers.SelectedIds, () => _document.SetLayersVisible([id], !_document.Tree[index].Visible));
    }
    private void SetSelectedLayerVisibility(bool visible)
    {
        PrepareSourceEdit(); var ids = _layers.SelectedIds;
        if (ids.Length > 0) CommitLayerManagement(ids, () => _document.SetLayersVisible(ids, visible));
    }
    private void MoveLayerRows(Guid[] ids, Guid target, XyvLayerDrop drop)
    {
        PrepareSourceEdit();
        CommitLayerManagement(ids, () => _document.MoveLayers(ids, target, drop));
    }
    private void CommitLayerManagement(Guid[] ids, Func<bool> change)
    {
        if (_animationMode) PauseAnimation();
        if (!change()) return;
        Refresh(ids.Length > 0 ? _document.IndexOf(ids[0]) : -1);
        _bindingLayers = true;
        try { _layers.SelectIds(ids); }
        finally { _bindingLayers = false; }
        if (_animationMode) EnterAnimation(false); else ApplyLayerFocus();
    }
}