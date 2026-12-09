using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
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
        var editor = new XylMathPanel(_status, () => { }, ExperimentDialog, true);
        _localModelEditor = editor;
        editor.OpenExperimentCopy(resources, commands, item.AssetId, model, definition =>
        {
            var compiled = resources.CompileXylMathModel(definition, item.AssetId);
            if (_running is not null) throw new InvalidOperationException("请先结束实验。");
            _session.ReplaceModelMaterial(item.AssetId, compiled); CloseModelCopy();
        });
        editor.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        { if ((e.KeyModifiers & KeyModifiers.Control) != 0) editor.HandleKeys(e); }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        var tools = Line(); tools.Children.Add(ButtonFor("放弃副本编辑 / 返回", CloseModelCopy));
        tools.Children.Add(editor.Toolbar);
        var layout = new Grid { RowDefinitions = new("Auto,*") };
        Place(layout, tools, 0, 0); Place(layout, editor, 1, 0);
        _materialView.Content = layout;
        _status("实验模型副本 · 应用后仅更新本次实验");
    }
    private void CloseModelCopy()
    {
        _localModelEditor = null;
        _materialView.Content = _showNodes ? _nodeView : _tableMaterials;
        Refresh();
    }
}