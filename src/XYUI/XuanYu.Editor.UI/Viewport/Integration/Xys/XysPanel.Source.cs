using Avalonia.Controls;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    internal ProjectResources? ProjectStorage { get; set; }
    internal Action? ResourcePackageCreated { get; set; }
    private Guid? _packageId;
    private ProjectResources RequireProjectStorage() => ProjectStorage ?? throw new InvalidOperationException("请先打开项目。");

    internal void EndProject()
    {
        ResetIndependentProject(); _timer.Stop(); ProjectStorage = null; _packageId = null; _path = null;
    }

    private Task OpenAsync()
    {
        Run(() =>
        {
            RequireValidSource(); var resources = RequireProjectStorage();
            if (!HasIndependentAsset && _packageId is null && _document.CanUndo) { Status("当前资源尚未保存，请先保存或使用批量导入。"); return; }
            var files = resources.EntityPackageFiles();
            if (files.Count == 0) { Status("当前项目 Entities 内没有 XYS 资源包，请先创建或导入。"); return; }
            var choice = EditorAssetChoices.Create(files.Select(path =>
                (Path.GetFileNameWithoutExtension(path), (string?)Path.GetRelativePath(resources.Project.RootPath, path))));
            choice.MinWidth = 280;
            ShowForm("打开当前项目 XYS 资源包", choice, () =>
            {
                OpenProjectPackage(files[choice.SelectedIndex]);
            });
        });
        return Task.CompletedTask;
    }

    internal void OpenProjectPackageFromTree(string path) => Run(() => OpenProjectPackage(path));

    internal void OpenDefaultProjectPackage()
    {
        if (HasIndependentAsset || ProjectStorage is not { } resources || _packageId is not null || _document.CanUndo || _document.CanRedo || _draft) return;
        Run(() =>
        {
            if (resources.DefaultEntityPackage() is { } path) OpenProjectPackage(path);
            else Status("请选择资源包打开，或新建 XYS 资源。");
        });
    }

    private void OpenProjectPackage(string path)
    {
        RequireValidSource(); LeaveIndependentForPackage(); var current = RequireProjectStorage();
        if (_packageId is null && _document.CanUndo) throw new InvalidOperationException("当前资源尚未保存，请先保存或使用批量导入。");
        _packageId = current.OpenEntityPackage(path, _document); _path = path;
        _resource = _field = _v2Field = _sourcePropertyKey = "";
        var root = Root;
        foreach (string section in new[] { "properties", "types", "components", "templates" })
        {
            if (root[section] is not JsonArray { Count: > 0 } entries) continue;
            var entry = entries[0]!; _section = section; _resource = XysResourceEdits.Id(entry);
            _mode = section switch { "components" => 1, "templates" => entry["members"] is JsonArray { Count: > 0 } ? 3 : 2, _ => 0 };
            break;
        }
        Refresh(true);
    }

    private Task SaveAsync(bool choose)
    {
        Run(() =>
        {
            if (!FlushSource()) return;
            if (HasIndependentAsset) { SaveIndependent(choose); return; }
            var resources = RequireProjectStorage();
            if (choose || _packageId is null)
            {
                var name = new TextBox { Text = "entities.json", MinWidth = 240 };
                ShowForm("保存至当前项目 Entities", name, () =>
                {
                    var current = RequireProjectStorage();
                    string path = current.CreateEntityPackage(name.Text ?? "", _document);
                    _packageId = current.ReadIdentity(path)!.Value; _path = path;
                    RefreshPackageCaption(); Status("已保存项目资源：" + path);
                    ResourcePackageCreated?.Invoke();
                });
                return;
            }
            SaveBoundPackage(resources, _packageId.Value);
        });
        return Task.CompletedTask;
    }

    private void AutoSave()
    {
        if (HasIndependentAsset) { RequireValidSource(); SaveIndependent(false); return; }
        if (_packageId is not { } id) return;
        try { SaveBoundPackage(RequireProjectStorage(), id); Status("已自动保存：" + _path); }
        catch (Exception e) { Status("自动保存失败：" + e.Message); }
    }
}