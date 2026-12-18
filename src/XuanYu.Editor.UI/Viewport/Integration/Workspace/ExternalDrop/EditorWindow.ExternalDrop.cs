using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Xyv;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    private void BindExternalFileDrop()
    {
        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragOverEvent, OnExternalDragOver, RoutingStrategies.Bubble, true);
        AddHandler(DragDrop.DropEvent, OnExternalDrop, RoutingStrategies.Bubble, true);
    }
    private void OnExternalDragOver(object? sender, DragEventArgs e)
    {
        if (e.DataTransfer.Formats.Contains(DataFormat.File))
        { e.DragEffects = _wb.IsSimulating ? DragDropEffects.None : DragDropEffects.Copy; e.Handled = true; }
        else if (_wb.CurrentId == PageId.Tools && _xyv.IsVectorCanvasDrop(e) &&
            _leftPanel.ProjectPanel.GraphicDragPath(e.DataTransfer) is not null)
        { e.DragEffects = DragDropEffects.Copy; e.Handled = true; }
    }
    private void OnExternalDrop(object? sender, DragEventArgs e)
    {
        if (!e.DataTransfer.Formats.Contains(DataFormat.File))
        {
            if (_wb.CurrentId == PageId.Tools && _xyv.IsVectorCanvasDrop(e) &&
                _leftPanel.ProjectPanel.GraphicDragPath(e.DataTransfer) is { } asset)
                CompleteDrop(e, () => _xyv.DropGraphicFiles([asset], false, _xyv.DropPoint(e)));
            return;
        }
        CompleteDrop(e, () =>
        {
            var items = e.DataTransfer.TryGetFiles() ?? [];
            var paths = items.Select(item => item is IStorageFile && item.TryGetLocalPath() is { } path
                ? Path.GetFullPath(path) : throw new InvalidOperationException("仅支持本地文件，不支持拖入目录。"))
                .Distinct(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal).ToArray();
            RouteDroppedFiles(paths, e);
        });
    }
    private void CompleteDrop(DragEventArgs e, Action action)
    {
        e.Handled = true; e.DragEffects = DragDropEffects.None;
        try
        {
            if (_wb.IsSimulating) throw new InvalidOperationException("请先停止模拟。");
            action(); e.DragEffects = DragDropEffects.Copy;
        }
        catch (Exception error)
        {
            _wb.Log.Write($"[XYA/拖入] {error.Message}");
            ShowDropError(error.Message);
        }
    }
    private void RouteDroppedFiles(string[] paths, DragEventArgs e)
    {
        if (paths.Length == 0) return;
        if (paths.Any(p => ProjectFileFormats.CanonicalExtension(p) == ProjectFileFormats.SceneExtension))
        {
            if (paths.Length != 1) throw new InvalidOperationException("一次只能打开一个场景，请单独拖入 .xyscn。");
            _wb.OpenProjectScene(paths[0]); return;
        }
        if (_wb.Project.Resources is not { } resources) throw new InvalidOperationException("请先新建或打开项目，再拖入 SVG / JSON。");
        if (paths.Any(p => Extension(p) is not (".svg" or ".json"))) throw new InvalidOperationException("仅支持 SVG、JSON 与 XYSCN 文件。");
        bool tools = _wb.CurrentId == PageId.Tools;
        var svg = paths.Where(p => Extension(p) == ".svg").ToArray();
        bool store = svg.Length != 0 && tools && _xyv.IsGraphicDockDrop(e);
        XyvPoint? point = svg.Length != 0 && tools && _xyv.IsVectorCanvasDrop(e) ? _xyv.DropPoint(e) : null;
        var json = paths.Where(p => Extension(p) == ".json").ToArray();
        var xys = json.Where(IsXysFile).ToArray();
        var loose = json.Except(xys).ToArray();
        if (loose.Length != 0) ImportDroppedJson(resources, loose, e);
        if (svg.Length != 0) { _wb.SwitchTo(PageId.Tools); _xyv.DropGraphicFiles(svg, store, point); }
        if (xys.Length != 0) _xyv.DropXysFiles(xys);
    }
    private static string Extension(string path) => Path.GetExtension(path).ToLowerInvariant();
    private static bool IsXysFile(string path)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(path));
        return json.RootElement.ValueKind == JsonValueKind.Object && json.RootElement.TryGetProperty("format", out var value) &&
            value.ValueKind == JsonValueKind.String && value.GetString() == "XYS";
    }
}