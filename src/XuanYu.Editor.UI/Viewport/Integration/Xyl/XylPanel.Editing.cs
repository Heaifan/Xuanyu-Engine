using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private void ApplyForm()
    {
        RequireValidSource();
        bool changed = _document.ApplyTable(_name.Text ?? "", _description.Text ?? "",
            _parameterRows.Select(r => r.Snapshot()), _outputRows.Select(r => r.Snapshot()));
        _syncing = true;
        try
        {
            if (changed) _source.Text = _document.Source;
            _sourceSnapshot = _source.Text ?? "";
            _formDraft = false; _source.IsReadOnly = false;
            foreach (var row in _parameterRows.Concat(_outputRows)) row.AcceptName();
        }
        finally { _syncing = false; }
        IndexModelSource(); RefreshModelViews(); RestoreModelSelection();
        ReportLegacySave();
    }
    private void RequireValidSource()
    {
        if ((_source.Text ?? "") != _sourceSnapshot) throw new InvalidOperationException("请先 Ctrl+Enter 确认 JSON 草稿。");
        if (_sourceInvalid) throw new InvalidOperationException("请先修复或放弃 JSON 草稿。");
    }
    private void History(bool redo)
    {
        RequireClean();
        if (redo ? _document.Redo() : _document.Undo()) Refresh(true);
        else Status(redo ? "没有可重做的操作" : "没有可撤销的操作");
    }
    private void CheckModel()
    {
        RequireClean();
        try
        {
            var result = _document.Model.Evaluate();
            _modelResult.Text = string.Join("    ·    ", result.Select(pair => $"{pair.Key} = {XylEditRow.FormatValue(pair.Value)}"));
            Status(_modelResult.Text);
        }
        catch (Exception error) { _modelResult.Text = "计算失败：" + error.Message; throw; }
    }
    private void AddParameter(XylModelParameter p)
    {
        var row = new XylEditRow(p.Name, XylEditRow.FormatValue(p.DefaultValue), p.Unit, p.Description, null, MarkForm,
            r => Run(() => { RequireValidSource(); _parameterRows.Remove(r); _parameters.Children.Remove(r); MarkForm(); }), commitName: true);
        _parameterRows.Add(row); _parameters.Children.Add(row); BindModelRow(row, "parameters"); row.EditUnitRequested += EditModelUnit;
    }
    private void AddOutput(XylModelOutput o)
    {
        var row = new XylEditRow(o.Name, o.Expression, o.Unit, o.Description, o.IsBoolean, MarkForm,
            r => Run(() => { RequireValidSource(); _outputRows.Remove(r); _outputs.Children.Remove(r); MarkForm(); }), commitName: true);
        _outputRows.Add(row); _outputs.Children.Add(row); BindModelRow(row, "outputs"); row.EditUnitRequested += EditModelUnit; row.EditFormulaRequested += EditModelFormula;
    }
    private void AddDefaultParameter()
    {
        RequireValidSource(); AddParameter(new(NextIdentifier("p"), XylValue.FromNumber(0))); MarkForm();
    }
    private void AddDefaultOutput()
    {
        RequireValidSource(); AddOutput(new(NextIdentifier("y"), "0")); MarkForm();
    }
    private string NextIdentifier(string prefix)
    {
        var names = _parameterRows.Concat(_outputRows).Select(r => r.Identifier).ToHashSet(StringComparer.Ordinal);
        int index = 1;
        while (names.Contains(prefix + index)) index++;
        return prefix + index;
    }
}