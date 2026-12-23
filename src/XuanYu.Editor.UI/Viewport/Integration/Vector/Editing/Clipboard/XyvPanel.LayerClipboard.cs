using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Input;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private string? _copiedLayers;
    private void WireLayerClipboard()
    {
        _layers.LayerCopyRequested+=()=>Run(()=>CopyLayers(false));
        _layers.LayerCutRequested+=()=>Run(()=>CopyLayers(true));
        _layers.LayerPasteRequested+=()=>Run(()=>PasteLayers(false));
        _layers.LayerDuplicateRequested+=()=>Run(DuplicateLayers);
        _layers.LayerExportRequested+=()=>Run(()=>ShowExport(true));
        _layers.ReferenceOpenRequested+=()=>Run(OpenReferenceSource);
        _layers.ReferenceDetachRequested+=()=>Run(DetachSelectedReference);
        _layers.ReferenceRefreshRequested+=()=>Run(()=>{ PrepareEdit(); RefreshCompositeReferences(); });
    }
    private void CopyLayers(bool cut)
    {
        PrepareSourceEdit(); if(_animationMode) PauseAnimation();
        var indices=_layers.SelectedIndices.ToArray();
        if(indices.Length==0) throw new InvalidOperationException("请选择图层。");
        _copiedLayers=cut?_document.CutLayers(indices):_document.CopyLayers(indices);
        if(cut) { Refresh(-1); if(_animationMode) EnterAnimation(false); }
        _status.Text=cut?"已剪切图层":"已复制图层";
    }
    private void DuplicateLayers() { CopyLayers(false); PasteLayers(true); }
    private void PasteLayers(bool duplicate)
    {
        if(_copiedLayers is null) throw new InvalidOperationException("图层剪贴板为空。");
        PrepareSourceEdit(); if(_animationMode) PauseAnimation();
        int[] indices=_document.PasteLayers(_copiedLayers);
        Refresh(indices.FirstOrDefault(-1));
        if(indices.Length>0) _layers.SelectIds(indices.Select(i=>_document.Tree[i].Id));
        if(_animationMode) EnterAnimation(false);
        else if(duplicate && indices.Length==1 && _document.Animations.Count==0) _canvas.BeginDuplicateMove();
        _status.Text="已粘贴图层";
    }
    private bool TryLayerClipboard(KeyEventArgs e)
    {
        Action? action = null;
        if (MatchesShortcut("edit.copy", e)) action = () => CopyLayers(false);
        else if (MatchesShortcut("edit.cut", e)) action = () => CopyLayers(true);
        else if (MatchesShortcut("edit.paste", e)) action = () => PasteLayers(false);
        else if (MatchesShortcut("edit.duplicate", e)) action = DuplicateLayers;
        if(action is null) return false;
        Run(action); return true;
    }
}