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
    private XylMathPanel _mathPanel = null!;
    private bool _mathActive = true;
    private bool HasPendingModelEdits => _mathActive ? _mathPanel.HasPendingEdits :
        _compositeActive ? _compositePanel.HasPendingEdits : _formDraft || _sourceInvalid ||
        (_source.Text ?? "") != _sourceSnapshot || _modelSession.IsDirty ||
        (_name.Text ?? "") != _document.Model.Definition.Name || (_description.Text ?? "") != _document.Model.Definition.Description ||
        _parameterRows.Concat(_outputRows).Any(r => r.HasPendingFields);
    private ProjectResources ModelResources => _modelResources ?? throw new InvalidOperationException("请先打开项目。");

    private void BindModelAssets(ProjectContext context, LeftProjectPanel commands)
    {
        _modelResources = context.Resources;
        _modelCommands = commands;
        _compositePanel.Bind(context.Resources, commands); _mathPanel.Bind(context, commands);
        Experiment.Bind(context, commands);
    }

    private void EndModelSession()
    {
        _cancelExperimentCopy?.Invoke();
        Experiment.End();
        _compositePanel.End(); _compositeActive = false; _mathPanel.End(); _mathActive = true;
        _modelResources = null; _modelCommands = null;
        _modelSelection = null; _modelSession.New(XylEditDocument.Blank()); Refresh(true);
    }

    internal void OpenModelAsset(string path) => Run(() =>
    {
        if (GuardExperimentCopy()) return;
        if (ProjectResourceTypes.Classify(Path.GetFileName(path), false) == ProjectResourceKind.XylCompositeModel)
        { OpenComposite(path); return; }
        Guid? activeId = _mathActive ? _mathPanel.AssetId : _compositeActive ? null : _modelSession.AssetId;
        if (!HasPendingModelEdits && activeId is Guid id && ModelResources.ReadIdentity(path) == id)
        { SwitchWorkspace(1); return; }
        ConfirmModelSwitch(() => OpenSingleModel(path));
    });

    private void OpenSingleModel(string path)
    {
        var (id, model) = ModelResources.OpenXylModel(path);
        if (model is XylCompiledMathModel math)
        { _mathPanel.Open(id, math); _mathActive = true; ResetLegacyModel(); }
        else if (model is XylCompiledModel basic)
        { _modelSession.Open(id, basic); LeaveComposite(); _mathPanel.New(); _mathActive = false; _modelSelection = null; Refresh(true); }
        else throw new InvalidOperationException("请选择数学模型资产。");
        SwitchWorkspace(1); _modelCommands?.LocateToolResource(path);
        Status("已打开模型：" + Path.GetFileName(path));
    }
    private void ResetLegacyModel()
    { LeaveComposite(); _modelSession.New(XylEditDocument.Blank()); _modelSelection = null; Refresh(true); }

    private void ConfirmModelSwitch(Action action)
    {
        if (!HasPendingModelEdits) { action(); return; }
        var commands = _modelCommands ?? throw new InvalidOperationException("请先打开项目。");
        commands.ShowPrompt("切换模型", "当前模型存在未保存修改，是否放弃？", null, "放弃并切换",
            () => Run(action), this, dangerous: true);
    }

    private void SaveModel(bool copy = false)
    {
        FlushModelSource(); RequireValidSource();
        if (_formDraft) ApplyForm();
        var resources = ModelResources;
        if (!copy && _modelSession.AssetId is not null)
        { FinishModelSave(_modelSession.Save(resources)); return; }
        var commands = _modelCommands ?? throw new InvalidOperationException("资源浏览器未接入。");
        var name = new TextBox { Text = _document.Model.Definition.Name + (copy ? "_副本" : "") };
        commands.ShowPrompt(copy ? "另存为旧版模型" : "保存旧版模型", "保存至 Lab/Models（.xymdl）",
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
        Status("已保存旧版模型：" + Path.GetFileName(path));
    }
}