using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private void Pick(bool model)
    {
        var resources = _resources ?? throw new InvalidOperationException("请先打开项目。");
        var commands = _commands ?? throw new InvalidOperationException("资源浏览器未接入。");
        var paths = (model ? resources.XylModelFiles() : resources.XylObjectFiles()).ToArray();
        var picker = new EditorProjectAssetPicker(resources.Project.RootPath, paths,
            model ? "模型" : "对象", model ? "Types/code" : "Types/xyl-object");
        commands.ShowPrompt(model ? "选择模型" : "选择对象", "当前项目资源 · 双击资产或选择后点击添加", picker.View, "添加", () =>
        {
            if (picker.SelectedPath is not { } path) throw new InvalidOperationException("请选择资源文件。");
            AddMaterial(path, model);
        }, this, maxWidth: 620, bindConfirm: action => picker.Confirm = action);
    }
}
