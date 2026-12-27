using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private Control BuildTools(Action newModel)
    {
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs };
        void Tool(string name, string icon, Action action, bool labeled = false, string? shortLabel = null)
        {
            tools.Children.Add(XylWorkspaceVisuals.Command(name, icon, () => Run(action), labeled, shortLabel));
        }
        if (!_experimentCopy)
        {
            Tool("新建模型", EditorIconPaths.NewFile, newModel, true, "新建");
            Tool("保存模型 Ctrl+S", EditorIconPaths.Save, () => Save(false), true, "保存");
            Tool("另存为", EditorIconPaths.SaveAs, () => Save(true), true);
        }
        Tool("放弃无效草稿", EditorIconPaths.Close, () => Refresh(true));
        Tool("撤销", EditorIconPaths.Undo, () => History(false));
        Tool("重做", EditorIconPaths.Redo, () => History(true));
        Tool("检查模型", EditorIconPaths.Check, Evaluate);
        tools.Children.Add(EditorContainerLayout.Divider());
        _tableMode = XylWorkspaceVisuals.ModeButton("表格", () => Run(() => SwitchGraph(false)));
        _graphMode = XylWorkspaceVisuals.ModeButton("节点", () => Run(() => SwitchGraph(true)));
        _tableMode.Height = _tableMode.MinHeight = _graphMode.Height = _graphMode.MinHeight = 28;
        tools.Children.Add(_tableMode); tools.Children.Add(_graphMode);
        TopToolRow.Paint(_tableMode, true); tools.Children.Add(BuildMathViewModes()); return tools;
    }
    private void Save(bool copy)
    {
        if (_experimentCopy)
        {
            if (copy) throw new InvalidOperationException("实验副本不另存为资产，请使用应用并返回。");
            ApplyExperimentCopy(); return;
        }
        FlushSource(); RequireSource(); var resources = ResourcesOfModel;
        if (!copy && _session.AssetId is not null) { FinishSave(_session.Save(resources)); return; }
        var commands = _commands ?? throw new InvalidOperationException("资源浏览器未接入。");
        var name = new TextBox { Text = _session.Definition.Name + (copy ? "_副本" : "") };
        commands.ShowPrompt(copy ? "另存为模型" : "保存模型", "保存至 Lab/Models（.xymdl）",
            name, "保存", () => Run(() => { RequireSource(); FinishSave(_session.Save(resources, name.Text ?? "")); }), this);
    }
    private void FinishSave(string path)
    {
        _commands?.RefreshToolTree(path); _commands?.LocateToolResource(path);
        _status("已保存模型：" + Path.GetFileName(path));
        try { PersistGraphLayout(true); }
        catch (Exception error) { throw new InvalidOperationException("模型已保存，但" + error.Message, error); }
        Refresh(true);
    }
    private void Evaluate()
    {
        RequireSource(); ClearResults(); _previewTimer?.Stop(); RefreshGraph();
        var trace = _session.Evaluate(ResourcesOfModel);
        if (trace.Error is { } error) throw error;
        ShowResults(trace);
        RefreshGraph();
        _status("计算通过");
    }

    internal void SaveCurrentAsset() => Run(() => Save(false));
    internal void SaveBoundAsset(List<string> issues)
    {
        if (!HasPendingEdits) return;
        if (_session.AssetId is null) { issues.Add("XYL 数学模型尚未绑定资产。"); return; }
        Save(false);
    }
}