using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private Task CreateAsync()
    {
        ShowCreateProjectDialog();
        return Task.CompletedTask;
    }

    private async Task OpenAsync()
    {
        string? path = await PickFolderAsync("选择包含 project.xyproject 的目录");
        if (path is not null) await OpenPathAsync(path);
    }

    private Task OpenPathAsync(string path)
    {
        var project = Context.Open(path);
        _wb.Log.Write($"[XYA/项目] 已打开：{project.RootPath}");
        return Task.CompletedTask;
    }

    private Task CloseAsync()
    {
        if (Context.Current is null) return Task.CompletedTask;
        ShowPrompt("关闭项目", "关闭后将清空专业工具的编辑页和未保存草稿。请先保存需要保留的 SVG 与 XYS 资源包。当前世界场景仍需单独保存。",
            null, "关闭", () =>
            {
                string path = Context.Current!.RootPath;
                Context.Close();
                _wb.Log.Write($"[XYA/项目] 已关闭：{path}");
            });
        return Task.CompletedTask;
    }

    private async Task<string?> PickFolderAsync(string title)
    {
        var owner = TopLevel.GetTopLevel(this) ?? throw new InvalidOperationException("找不到所属窗口。");
        var folders = await owner.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = title, AllowMultiple = false
        });
        if (folders.Count == 0) return null;
        return folders[0].TryGetLocalPath() ?? throw new NotSupportedException("仅支持本地项目目录。");
    }

    private Task OpenDirectoryAsync()
    {
        if (Context.Current is not { } project) return Task.CompletedTask;
        string path = project.RootPath;
        var info = new ProcessStartInfo(path) { UseShellExecute = true };
        using var process = Process.Start(info);
        return Task.CompletedTask;
    }
}