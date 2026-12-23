using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    internal Func<bool>? XylPendingEdits { get; set; }
    internal Action<Action>? CloseWithXylDiscard { get; set; }
    internal Window? ProjectDialogOwner { get; set; }
    private Task CreateAsync()
    {
        ShowCreateProjectDialog();
        return Task.CompletedTask;
    }
    private async Task OpenAsync()
    {
        string? path = await PickFolderAsync("选择包含 project.xyprj（兼容旧 project.xyproject） 的目录");
        if (path is not null) await OpenPathAsync(path);
    }
    private Task OpenPathAsync(string path)
    {
        var project = _wb.OpenProject(path);
        _wb.Log.Write($"[XYA/项目] 已打开：{project.RootPath}");
        return Task.CompletedTask;
    }
    private Task CloseAsync()
    {
        if (Context.Current is null) return Task.CompletedTask;
        bool dirty = XylPendingEdits?.Invoke() == true;
        string message = "当前世界场景将保存。请先保存需要保留的 SVG 与 XYS 草稿。";
        if (dirty) message += "\nXYS、XYL 或 XYR 有未保存修改。取消后可返回保存；继续关闭将丢弃未保存修改。";
        ShowPrompt("关闭项目", message, null, dirty ? "放弃并关闭" : "关闭", () =>
        {
            string path = Context.Current!.RootPath;
            if (dirty && CloseWithXylDiscard is { } close) close(_wb.CloseProject);
            else _wb.CloseProject();
            _wb.Log.Write($"[XYA/项目] 已关闭：{path}");
        }, ProjectDialogOwner ?? (Control)this, dangerous: dirty);
        return Task.CompletedTask;
    }
    private async Task<string?> PickFolderAsync(string title)
    {
        var owner = TopLevel.GetTopLevel(this) ?? throw new InvalidOperationException("找不到所属窗口。");
        var folders = await owner.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        { Title = title, AllowMultiple = false });
        if (folders.Count == 0) return null;
        return folders[0].TryGetLocalPath() ?? throw new NotSupportedException("仅支持本地项目目录。");
    }
    private Task OpenDirectoryAsync()
    {
        if (Context.Current is not { } project) return Task.CompletedTask;
        using var process = Process.Start(new ProcessStartInfo(project.RootPath) { UseShellExecute = true });
        return Task.CompletedTask;
    }
}