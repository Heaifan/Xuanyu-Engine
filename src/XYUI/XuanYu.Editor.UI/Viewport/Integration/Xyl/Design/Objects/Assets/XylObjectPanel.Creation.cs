using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private void AddObject()
    {
        RequireObjectClean();
        var assets = RequireAssets();
        var resources = _context!.Resources!;
        var commands = _assetCommands ?? throw new InvalidOperationException("资源浏览器未接入。");
        var name = new TextBox { Text = "新建对象" };
        commands.ShowPrompt("新建对象", "输入对象名称，确认后保存至 Lab/Objects。", name, "创建", () =>
        {
            if (!ReferenceEquals(_assets, assets)) throw new InvalidOperationException("当前项目已改变。");
            RequireObjectClean();
            _commitField?.Invoke(); _commitDescription?.Invoke();
            string title = (name.Text ?? "").Trim();
            string path = resources.CreateXylObject(title, new(Guid.NewGuid(), title, []));
            Guid id = assets.Open(path);
            _expanded.Add(id); _search.Text = ""; RenderRows(); Select(id, null); Inspect();
            FinishAssetSave(path);
        }, this);
    }
}