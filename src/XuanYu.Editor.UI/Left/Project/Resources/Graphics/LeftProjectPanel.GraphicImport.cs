using Avalonia.Controls;
using Avalonia.Platform.Storage;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    internal void OpenGraphicInTool(ProjectFileNode node)
    {
        if (CanOpenToolResource(node)) ToolResourceOpenRequested?.Invoke(node.Path);
    }

    internal Task ImportGraphicResourcesAsync(ProjectFileNode target) => RunAsync(async () =>
    {
        RequireFileManager();
        if (_wb.IsSimulating) throw new InvalidOperationException("请先停止模拟。");
        var resources = RequireResources(); string parent = TargetDirectory(target);
        var owner = TopLevel.GetTopLevel(this) ?? throw new InvalidOperationException("找不到所属窗口。");
        var files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        { Title = "导入 SVG 为元素", AllowMultiple = true, FileTypeFilter = [new("SVG") { Patterns = ["*.svg"] }] });
        if (files.Count == 0) return;
        var paths = files.Select(file => file.TryGetLocalPath() ?? throw new NotSupportedException("仅支持本地 SVG。")).ToArray();
        ApplyFileOperation(resources, () =>
        {
            string? last = null;
            foreach (string path in paths) { last = resources.ImportGraphicFile(path, parent); _wb.Log.Write($"[XYA/图形导入] {last}"); }
            return last;
        });
    });
}