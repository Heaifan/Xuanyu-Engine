using Avalonia.Controls;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private Guid? ReferenceOwner => _assetPages.TryGetValue(_document,out var binding) ? binding.Id : null;
    private bool IsAssetReferenced(Guid id) => AssetInUse?.Invoke(id)==true ||
        _entityWorkspace?.UsesAsset(id)==true || _pages.Items.Any(p=>p.Document.ReferenceIds.Contains(id));

    private void InsertAssetReference(string path,XyvPoint? point=null)
    {
        PrepareSourceEdit(); if(_animationMode) PauseAnimation();
        if (_document.SymbolKind!=SymbolDocumentKind.Composite)
            throw new InvalidOperationException("请先打开或新建组合。");
        var id = _sharedLibrary.GetOrCreateId(path);
        if (!ReferenceEquals(Child,_vectorWorkspace)) ShowVectorWorkspace();
        Refresh(_document.AddReference(_sharedLibrary,id,point,ReferenceOwner));
        if(_animationMode) EnterAnimation(false);
        _status.Text = $"已添加引用：{Path.GetFileNameWithoutExtension(path)}";
    }

    private void RefreshCompositeReferences()
    {
        if (_document.ReferenceIds.Count==0) return;
        var id = _layers.SelectedId;
        if (_document.RefreshReferences(_sharedLibrary,ReferenceOwner)) Refresh(_document.IndexOf(id));
    }

    private void OpenReferenceSource()
    {
        var id = SelectedReference();
        string path = _sharedLibrary.Find(id) ?? throw new InvalidOperationException("源资产已不存在。");
        OpenLibraryAsset(path);
    }

    private void DetachSelectedReference()
    {
        PrepareEdit(); SelectedReference();
        var selected = _layers.SelectedId;
        _document.DetachReference(_layers.SelectedIndex);
        Refresh(_document.IndexOf(selected));
        _status.Text="已解除资产引用，图形可独立编辑。";
    }

    private Guid SelectedReference() => _layers.SelectedIndex>=0 && _document.ReferenceId(_layers.SelectedIndex) is { } id
        ? id : throw new InvalidOperationException("请选择资产引用图层。");
}