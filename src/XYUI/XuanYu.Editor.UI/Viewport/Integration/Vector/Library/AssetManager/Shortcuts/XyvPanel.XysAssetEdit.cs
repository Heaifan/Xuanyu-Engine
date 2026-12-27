using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private sealed record XysAssetEdit(XyvDocument Document, Action<Guid> Bind);
    private XysAssetEdit? _xysAssetEdit;
    private readonly StackPanel _xysReturnCommands = new()
    { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs, IsVisible = false };

    private Control BuildXysReturnCommands()
    {
        Add(_xysReturnCommands, "导出并返回", () =>
        {
            RequireXysAssetPage(); ShowExport();
        });
        Add(_xysReturnCommands, "取消并返回", () =>
        {
            if (_animationMode) PauseAnimation();
            ReturnToEntityWorkspace();
        });
        return _xysReturnCommands;
    }
    private void BeginXysAssetEdit(string? path, string name, Action<Guid> bind)
    {
        PrepareSourceEdit();
        if (_animationMode) SetMode(false);
        if (path is null) OpenPage(NewDocument(), name);
        else OpenLibraryAsset(path);
        _xysAssetEdit = new(_document, bind);
        ShowVectorWorkspace();
        NavigateToolRequested?.Invoke(0);
        _status.Text = "来自 XYS：保存原资产或导出新资产后返回世界实体编辑。";
    }
    private void RequireXysAssetPage()
    {
        if (!IsXysAssetPage(_document)) throw new InvalidOperationException("请切回来自 XYS 的图形编辑页。");
    }
    private bool IsXysAssetPage(XyvDocument source) => ReferenceEquals(_xysAssetEdit?.Document, source);
    private void CompleteXysAssetEdit(XyvDocument source, Guid id)
    {
        if (_xysAssetEdit is not { } edit || !ReferenceEquals(edit.Document, source)) return;
        edit.Bind(id);
        if (_animationMode) PauseAnimation();
        ReturnToEntityWorkspace();
    }
}