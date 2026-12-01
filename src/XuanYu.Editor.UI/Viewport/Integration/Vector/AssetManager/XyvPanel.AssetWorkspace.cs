using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private Control _vectorWorkspace = null!, _vectorToolbar = null!;
    private XyaPanel? _assetWorkspace;
    private readonly Button _xyvTab = new() { Content="XYV 矢量与动画" }, _xyaTab = new() { Content="XYA 资产管理" };
    internal Func<Guid,bool>? AssetInUse { get; set; }
    private Control BuildAssetWorkspaceToolbar()
    {
        var row=new StackPanel { Orientation=Orientation.Horizontal,Spacing=4 };
        StyleButton(_xyvTab); StyleButton(_xyaTab); TopToolRow.Paint(_xyvTab,true);
        _xyvTab.Click+=(_,_)=>Run(ShowVectorWorkspace); _xyaTab.Click+=(_,_)=>Run(ShowAssetManager);
        row.Children.Add(_xyvTab); row.Children.Add(_xyaTab);
        _vectorToolbar=BuildModeToolbar(); row.Children.Add(_vectorToolbar); return row;
    }
    private void ShowAssetManager()
    {
        PrepareSourceEdit(); if(_animationMode) PauseAnimation();
        _assetWorkspace??=new XyaPanel(_sharedLibrary, path=>{ ShowVectorWorkspace(); OpenLibraryAsset(path); },
            (path,open)=>AssetTile(path,142,open), IsAssetReferenced, CreateSymbolPage);
        Child=_assetWorkspace; _vectorToolbar.IsVisible=false;
        TopToolRow.Paint(_xyvTab,false); TopToolRow.Paint(_xyaTab,true); _assetWorkspace.Reload();
    }
    private void ShowVectorWorkspace()
    {
        Child=_vectorWorkspace; _vectorToolbar.IsVisible=true;
        TopToolRow.Paint(_xyvTab,true); TopToolRow.Paint(_xyaTab,false); RefreshLibrary();
    }
}