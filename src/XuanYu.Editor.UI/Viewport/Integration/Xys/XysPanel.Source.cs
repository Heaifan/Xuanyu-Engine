using Avalonia.Controls;
using Avalonia.Input.Platform;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    internal ProjectResources? ProjectStorage { get; set; }
    private Guid? _packageId;
    private ProjectResources RequireProjectStorage() => ProjectStorage ?? throw new InvalidOperationException("请先打开项目。");

    internal void EndProject()
    {
        _timer.Stop(); ProjectStorage = null; _packageId = null; _path = null;
    }

    private Task OpenAsync()
    {
        Run(() =>
        {
            RequireValidSource(); var resources = RequireProjectStorage();
            if (_packageId is null && _document.CanUndo) { Status("当前资源尚未保存，请先保存或使用批量导入。"); return; }
            var files = resources.EntityPackageFiles();
            if (files.Count == 0) { Status("当前项目 Entities 内没有 JSON，请先新建资源包或导入旧 JSON。"); return; }
            var choice = new ComboBox { ItemsSource = files.Select(path => Path.GetRelativePath(resources.Project.RootPath, path)).ToArray(),
                SelectedIndex = 0, MinWidth = 280 };
            ShowForm("打开当前项目 XYS 资源包", choice, () =>
            {
                OpenProjectPackage(files[choice.SelectedIndex]);
            });
        });
        return Task.CompletedTask;
    }

    internal void OpenProjectPackageFromTree(string path) => Run(() => OpenProjectPackage(path));

    private void OpenProjectPackage(string path)
    {
        RequireValidSource(); var current = RequireProjectStorage();
        if (_packageId is null && _document.CanUndo) throw new InvalidOperationException("当前资源尚未保存，请先保存或使用批量导入。");
        _packageId = current.OpenEntityPackage(path, _document); _path = path;
        _resource = _field = _v2Field = ""; Refresh(true);
    }

    private Task SaveAsync(bool choose)
    {
        Run(() =>
        {
            RequireValidSource(); var resources = RequireProjectStorage();
            if (choose || _packageId is null)
            {
                var name = new TextBox { Text = "entities.json", MinWidth = 240 };
                ShowForm("保存至当前项目 Entities", name, () =>
                {
                    var current = RequireProjectStorage();
                    string path = current.CreateEntityPackage(name.Text ?? "", _document);
                    _packageId = current.ReadIdentity(path)!.Value; _path = path;
                    RefreshPackageCaption(); Status("已保存项目资源：" + path);
                });
                return;
            }
            _path = resources.UpdateEntityPackage(_packageId.Value, _document);
            RefreshPackageCaption(); Status("已保存项目资源：" + _path);
        });
        return Task.CompletedTask;
    }

    private void AutoSave()
    {
        if (_packageId is not { } id) return;
        try { _path = RequireProjectStorage().UpdateEntityPackage(id, _document); RefreshPackageCaption(); Status("已自动保存：" + _path); }
        catch (Exception e) { Status("自动保存失败：" + e.Message); }
    }
    private async Task CopyAsync() { try { if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard) await clipboard.SetTextAsync(_source.Text ?? ""); } catch (Exception e) { Status(e.Message); } }
}