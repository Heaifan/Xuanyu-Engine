using Avalonia.Controls;
using Avalonia.Platform.Storage;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    internal Task ImportResourcesAsync() => RunAsync(() => ImportResourcesAsync(null));
    internal Task ExportResourcesAsync() => RunAsync(() => ExportResourcesAsync(null));

    private async Task ImportResourcesAsync(ProjectFileNode? target)
    {
        var resources = RequireResources(); string parent = TargetDirectory(target);
        var owner = TopLevel.GetTopLevel(this) ?? throw new InvalidOperationException("找不到所属窗口。");
        var files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        { Title = "导入普通资源文件", AllowMultiple = true });
        if (files.Count == 0) return;
        var paths = files.Select(file => file.TryGetLocalPath() ?? throw new NotSupportedException("仅支持本地文件。" )).ToArray();
        ApplyFileOperation(resources, () =>
        {
            string? last = null;
            foreach (string path in paths) { last = resources.ImportFile(path, parent); _wb.Log.Write($"[XYA/导入] {last}"); }
            return last;
        });
    }

    private async Task ImportDirectoryAsync(ProjectFileNode? target)
    {
        var resources = RequireResources(); string parent = TargetDirectory(target);
        string? source = await PickFolderAsync("导入普通文件夹（重新分配资源 GUID）");
        if (source is null) return;
        ApplyFileOperation(resources, () => resources.ImportDirectory(source, parent));
    }

    private async Task ExportResourcesAsync(ProjectFileNode? target)
    {
        var resources = RequireResources(); var nodes = OperationNodes(target);
        string? parent = await PickFolderAsync("导出原始文件到项目外目录（不打包引用与身份元数据）");
        if (parent is null) return;
        if (!ReferenceEquals(resources, Context.Resources)) throw new InvalidOperationException("当前项目已改变。");
        foreach (var node in nodes)
            _wb.Log.Write($"[XYA/导出] {resources.Export(node.Path, parent)}");
    }
}