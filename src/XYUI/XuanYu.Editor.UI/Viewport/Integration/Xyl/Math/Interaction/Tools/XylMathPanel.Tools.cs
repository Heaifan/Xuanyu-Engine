using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private Control BuildTools(Action newModel)
    {
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        void Tool(string name, string icon, Action action)
        {
            var button = new Button(); TopToolRow.ConfigureCompactTool(button, name, icon);
            ((StackPanel)button.Content!).Children[1].IsVisible = false;
            button.Width = 28; button.Padding = new Thickness(0);
            button.Click += (_, _) => Run(action); tools.Children.Add(button);
        }
        if (!_experimentCopy)
        {
            Tool("新建模型", "M3 1 H10 L14 5 V15 H3 Z M8 6 V12 M5 9 H11", newModel);
            Tool("保存模型 Ctrl+S", "M2 2 H12 L14 4 V14 H2 Z M5 2 V6 H11 V2 M5 14 V9 H11 V14", () => Save(false));
            Tool("另存为", "M2 2 H11 V7 M2 2 V14 H8 M5 5 H8 M11 9 V15 M8 12 H14", () => Save(true));
        }
        Tool("放弃无效草稿", "M3 3 L13 13 M13 3 L3 13", () => Refresh(true));
        Tool("撤销", "M6 2 L1 7 6 12 M1 7 H10 Q15 7 15 13", () => History(false));
        Tool("重做", "M10 2 L15 7 10 12 M15 7 H6 Q1 7 1 13", () => History(true));
        Tool("检查模型", "M3 3 H13 V13 H3 Z M5 8 L7 10 L11 6", Evaluate);
        tools.Children.Add(EditorContainerLayout.Divider());
        _tableMode = GraphButton("表格", () => SwitchGraph(false));
        _graphMode = GraphButton("节点", () => SwitchGraph(true));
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