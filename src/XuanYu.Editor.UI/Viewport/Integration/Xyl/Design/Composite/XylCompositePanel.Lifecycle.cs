using Avalonia.Controls;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylCompositePanel
{
    private void Save(bool copy)
    {
        Flush(); RequireSource();
        if (!copy && _session.AssetId is not null) { FinishSave(_session.Save(ResourcesOfModel)); return; }
        var name = new TextBox { Text = Definition.Name + (copy ? "_副本" : ""), MinWidth = 260 };
        _dialog(copy ? "另存为复合模型" : "保存复合模型", name, () =>
        { RequireSource(); FinishSave(_session.Save(ResourcesOfModel, name.Text ?? "")); });
    }
    private void FinishSave(string path)
    {
        _commands?.RefreshToolTree(path); _commands?.LocateToolResource(path);
        _status("已保存复合模型：" + Path.GetFileName(path));
    }
    private void History(bool redo)
    {
        RequireSource();
        if (redo ? _session.Redo() : _session.Undo()) Refresh(true);
    }
    private void AutoSaveComposite()
    {
        if (_resources is null || _session.AssetId is null || !_session.IsDirty) return;
        try { _session.Save(_resources); Feedback("已保存复合模型 · " + Definition.Name, false); }
        catch (Exception error) { Feedback("待保存 · " + error.Message, true); }
    }
    private void Evaluate()
    {
        RequireSource(); var trace = _session.Evaluate(ResourcesOfModel);
        var lines = trace.Steps.Select(step => $"{step.Name}：{Format(step.Values)}" +
            (step.Error is null ? "" : " · " + step.Error.Message)).ToList();
        lines.Add(trace.Succeeded ? "输出：" + Format(trace.Values) : "计算失败：" + trace.Error!.Message);
        _result.Text = string.Join(Environment.NewLine, lines); _status(lines[^1]);
    }
    private static string Format(IReadOnlyDictionary<string, XylValue> values) =>
        string.Join(" · ", values.Select(v => $"{v.Key} = {XylEditRow.FormatValue(v.Value)}"));

    internal void SaveCurrentAsset() => Run(() => Save(false));
    internal void SaveBoundAsset(List<string> issues)
    {
        if (!HasPendingEdits) return;
        if (_session.AssetId is null) { issues.Add("XYL 复合模型尚未绑定资产。"); return; }
        Save(false);
    }
}