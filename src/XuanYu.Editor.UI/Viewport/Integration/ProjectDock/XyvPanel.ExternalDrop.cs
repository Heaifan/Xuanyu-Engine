using Avalonia;
using Avalonia.Input;
using XuanYu.Editor.Xyv;
using XuanYu.Editor.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    internal bool IsGraphicDockDrop(DragEventArgs e) => IsVectorTool && _graphicsDock is { } dock &&
        new Rect(dock.Bounds.Size).Contains(e.GetPosition(dock));

    internal bool IsVectorCanvasDrop(DragEventArgs e) => IsVectorTool && !_animationMode && !_canvas.IsWorkspaceGestureActive &&
        new Rect(_canvas.Bounds.Size).Contains(e.GetPosition(_canvas)) &&
        !(_navigatorOverlay.IsVisible && new Rect(_navigatorOverlay.Bounds.Size).Contains(e.GetPosition(_navigatorOverlay)));

    internal XyvPoint DropPoint(DragEventArgs e)
    {
        try { if (_canvas.TryAssetDrop(e.GetPosition(_canvas), out var point)) return point; }
        finally { _canvas.ClearAssetDrop(); }
        throw new InvalidOperationException("请将图形拖入画布有效区域。");
    }
    internal void DropGraphicFiles(IReadOnlyList<string> paths, bool store, XyvPoint? point)
    {
        var resources = _projectResources ?? throw new InvalidOperationException("请先打开项目。");
        PrepareSourceEdit();
        if (_animationMode) SetMode(false);
        ShowVectorWorkspace();
        string? target = null;
        try
        {
            foreach (string path in paths)
            {
                if (store)
                {
                    if (!_sharedLibrary.Contains(path)) { var preview = NewDocument(); ReadLibraryDocument(path, preview); }
                    target = resources.ImportGraphicFile(path, _graphicsTree?.DropDirectory);
                }
                else if (point is { } at)
                {
                    int index = _sharedLibrary.Contains(path)
                        ? _document.InsertAsset(_sharedLibrary, _sharedLibrary.GetOrCreateId(path), at, ReferenceOwner)
                        : _document.AppendSourceLayer(File.ReadAllText(path), at);
                    Refresh(index);
                }
                else OpenLibraryAsset(path);
            }
        }
        finally
        {
            if (store) { RefreshAssetViews(); if (target is not null) RevealGraphicAsset(target); }
        }
        _status.Text = store ? $"XYA · 已导入或定位 {paths.Count} 项图形" : $"XYV · 已加载 {paths.Count} 项图形";
        if (point is not null) _canvas.Focus();
    }
    internal void DropXysFiles(IReadOnlyList<string> paths)
    {
        var resources = _projectResources ?? throw new InvalidOperationException("请先打开项目。");
        ShowEntityWorkspace();
        if (paths.Count == 1 && resources.EntityPackageFiles().Contains(paths[0],
            OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal))
        { _entityWorkspace!.OpenProjectPackageFromTree(paths[0]); return; }
        var sources = paths.Select(File.ReadAllText).ToArray();
        _entityWorkspace!.ShowImport(sources.Length == 1 ? sources[0] : XysExternalImport.Combine(sources));
    }
}