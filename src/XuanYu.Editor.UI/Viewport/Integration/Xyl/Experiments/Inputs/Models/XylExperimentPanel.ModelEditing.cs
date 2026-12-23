using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private readonly ContentControl _materialView = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch };
    private Control _tableMaterials = null!;
    private XylMathPanel? _localModelEditor;
    private void EditModelCopy(XylExperimentModelEntry item)
    {
        if (_running is not null) throw new InvalidOperationException("请先结束实验。");
        var resources = _resources ?? throw new InvalidOperationException("请先打开项目。");
        var commands = _commands ?? throw new InvalidOperationException("请先打开项目。");
        if (item.Model is not XylCompiledMathModel model)
            throw new InvalidOperationException("本轮仅支持统一数学模型的完整副本编辑；旧版模型仍可修改实验输入。");
        var editor = new XylMathPanel(_status, () => { }, _showModelEditor, true);
        editor.OpenExperimentCopy(resources, commands, item.AssetId, model, definition =>
        {
            if (_running is not null) throw new InvalidOperationException("请先结束实验。");
            if (XylMathModelJson.Serialize(model.Definition) != XylMathModelJson.Serialize(definition))
                _session.ReplaceModelMaterial(item.InstanceId, resources.CompileXylMathModel(definition, item.AssetId));
            CloseModelCopy(true, item.Name);
        });
        _localModelEditor = editor;
        _showModelCopy(editor, () => CloseModelCopy(false, item.Name));
        SetOperationNotice("正在编辑模型副本：" + item.Name, neutral: true);
    }
    private void CloseModelCopy(bool applied, string name)
    {
        _localModelEditor?.StopExperimentCopy();
        _localModelEditor = null;
        _returnFromCopy();
        if (applied) { Refresh(); AutoSaveExperiment(); }
        SetOperationNotice((applied ? "模型副本已应用：" : "已取消模型副本编辑：") + name, neutral: !applied);
        _status(applied ? "实验模型副本已应用 · " + WorkspaceCaption : "已取消实验模型副本编辑 · " + WorkspaceCaption);
    }
}