using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using XuanYu.Editor.Pages;

namespace XuanYu.Editor.UI.Top.Persistence;

internal sealed class SceneFileCommands(Window owner, Workbench wb)
{
    private static readonly FilePickerFileType FileType = new("玄域场景") { Patterns = ["*.xyscn", "*.xyscene"] };
    private static readonly FilePickerFileType SaveType = new("玄域场景") { Patterns = ["*.xyscn"] };
    public Task OpenAsync() => RunAsync(OpenCoreAsync, "打开");
    public Task SaveAsync() => RunAsync(() => { wb.SaveProjectScene(); return Task.CompletedTask; }, "保存");
    public Task SaveAsAsync() => RunAsync(SaveAsCoreAsync, "另存为");

    private async Task OpenCoreAsync()
    {
        var files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        { Title = "打开 .xyscn 场景（自动绑定所属项目）", AllowMultiple = false, FileTypeFilter = [FileType],
            SuggestedStartLocation = await StartFolderAsync() });
        if (files.Count == 0) return;
        wb.OpenProjectScene(LocalPath(files[0]));
    }

    private async Task SaveAsCoreAsync()
    {
        if (wb.Project.Current is null) throw new InvalidOperationException("请先打开项目。");
        var file = await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        { Title = "保存 .xyscn 场景", SuggestedFileName = "Scene.xyscn", DefaultExtension = "xyscn",
            FileTypeChoices = [SaveType], ShowOverwritePrompt = true, SuggestedStartLocation = await StartFolderAsync() });
        if (file is not null) wb.SaveProjectSceneAs(LocalPath(file));
    }

    private async Task<IStorageFolder?> StartFolderAsync()
    {
        if (wb.Project.Current is not { } project) return null;
        string folder = Path.Combine(project.RootPath, "World");
        return await owner.StorageProvider.TryGetFolderFromPathAsync(Directory.Exists(folder) ? folder : project.RootPath);
    }

    private static string LocalPath(IStorageFile file) => file.TryGetLocalPath() ??
        throw new NotSupportedException("当前阶段仅支持本地场景路径。");

    private async Task RunAsync(Func<Task> action, string operation)
    {
        try { if (wb.IsSimulating) throw new InvalidOperationException("请先停止模拟。"); await action(); }
        catch (Exception error)
        {
            wb.Log.Write($"[XYA/场景] {operation}失败：{error.Message}");
            CenteredEditorDialog dialog = null!;
            var close = EditorDialogChrome.ActionButton("确定", () => dialog.Hide());
            dialog = new CenteredEditorDialog { Title = $"场景{operation}失败", Content = new TextBlock
                { Text = error.Message, MaxWidth = 400, TextWrapping = TextWrapping.Wrap },
                Footer = EditorDialogChrome.Actions(close) };
            dialog.ShowAt(owner);
        }
    }
}