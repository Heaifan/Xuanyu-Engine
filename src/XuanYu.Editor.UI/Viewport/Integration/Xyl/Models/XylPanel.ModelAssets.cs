using Avalonia.Controls;
using XuanYu.Core.Xyl;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private readonly XylModelEditSession _modelSession = new();
    private XylEditDocument _document => _modelSession.Document;
    private ProjectResources? _modelResources;
    private LeftProjectPanel? _modelCommands;
    private bool HasPendingModelEdits => _compositeActive ? _compositePanel.HasPendingEdits : _formDraft || _sourceInvalid ||
        (_source.Text ?? "") != _sourceSnapshot || _modelSession.IsDirty;
    private ProjectResources ModelResources => _modelResources ?? throw new InvalidOperationException("请先打开项目。");

    private void BindModelAssets(ProjectContext context, LeftProjectPanel commands)
    {
        _modelResources = context.Resources;
        _modelCommands = commands;
        _compositePanel.Bind(context.Resources, commands);
    }

    private void EndModelSession()
    {
        _compositePanel.End(); _compositeActive = false;
        _modelResources = null; _modelCommands = null;
        _modelSelection = null; _modelSession.New(XylEditDocument.Blank()); Refresh(true);
    }

    internal void OpenModelAsset(string path) => Run(() =>
    {
        if (ProjectResourceTypes.Classify(Path.GetFileName(path), false) == ProjectResourceKind.XylCompositeModel)
        { OpenComposite(path); return; }
        if (!_compositeActive && !HasPendingModelEdits && _modelSession.AssetId is Guid id && ModelResources.ReadIdentity(path) == id)
        { SwitchWorkspace(1); Refresh(true); return; }
        ConfirmModelSwitch(() =>
        {
            _modelSession.Open(ModelResources, path); LeaveComposite(); _modelSelection = null;
            SwitchWorkspace(1); Refresh(true);
            _modelCommands?.LocateToolResource(path);
            Status("已打开基础模型：" + Path.GetFileName(path));
        });
    });

    private void NewModel(XylModelDefinition definition) => ConfirmModelSwitch(() =>
    { _modelSession.New(definition); LeaveComposite(); _modelSelection = null; Refresh(true); SwitchWorkspace(1); });

    private void ConfirmModelSwitch(Action action)
    {
        if (!HasPendingModelEdits) { action(); return; }
        var commands = _modelCommands ?? throw new InvalidOperationException("请先打开项目。");
        commands.ShowPrompt("切换模型", "当前模型存在未保存修改，是否放弃？", null, "放弃并切换",
            () => Run(action), this);
    }

    private void SaveModel(bool copy = false)
    {
        RequireValidSource();
        if (_formDraft) ApplyForm();
        var resources = ModelResources;
        if (!copy && _modelSession.AssetId is not null)
        { FinishModelSave(_modelSession.Save(resources)); return; }
        var commands = _modelCommands ?? throw new InvalidOperationException("资源浏览器未接入。");
        var name = new TextBox { Text = _document.Model.Definition.Name + (copy ? "_副本" : "") };
        commands.ShowPrompt(copy ? "另存为基础模型" : "保存基础模型", "保存至 Simulation/Models（.xylmodel）",
            name, "保存", () =>
            {
                RequireValidSource();
                if (_formDraft) ApplyForm();
                FinishModelSave(_modelSession.Save(resources, name.Text ?? ""));
            }, this);
    }

    private void FinishModelSave(string path)
    {
        _modelCommands?.RefreshToolTree(path);
        _modelCommands?.LocateToolResource(path);
        Status("已保存基础模型：" + Path.GetFileName(path));
    }
}