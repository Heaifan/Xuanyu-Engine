using Avalonia.Controls;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyaPanel
{
    public void ConfirmSelection()=>Run(()=>_open(RequireAsset()));

    public void RestorePickerSelection(string? path)
    {
        if(path is null || !File.Exists(path) || !_library.Contains(path)) return;
        string folder=_library.FolderOf(path);
        if(!_nodes.ContainsKey(folder)) return;
        _motionChoice.SelectedIndex=2;
        SelectFolder(folder);
        var entries=VisibleAssetEntries();
        int index=Array.IndexOf(entries.ToArray(),path);
        if(index<0) return;
        _page=index/PageSize; RefreshAssets(); SelectAsset(path);
    }
}