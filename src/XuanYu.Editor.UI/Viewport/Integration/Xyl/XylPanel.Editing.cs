using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private void Load(XylModelDefinition definition)
    {
        RequireClean(); _document.ApplyDefinition(definition); Refresh(true);
    }
    private void ApplyForm()
    {
        RequireValidSource();
        var definition = new XylModelDefinition(_name.Text ?? "", _parameterRows.Select(r => r.Parameter()).ToArray(),
            _outputRows.Select(r => r.Output()).ToArray(), _description.Text ?? "");
        _document.ApplyDefinition(definition); Refresh(true);
    }
    private void OnSourceChanged()
    {
        if (_syncing || _formDraft || (!_sourceInvalid && _source.Text == _sourceSnapshot)) return;
        try
        {
            _document.ApplySource(_source.Text ?? ""); Refresh(false);
        }
        catch (Exception error)
        {
            _sourceInvalid = true; SetFormReadOnly(true);
            Status("JSON 无效，保留上次有效模型：" + error.Message);
        }
    }
    private void RequireValidSource()
    {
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
        var result = _document.Model.Evaluate();
        Status(string.Join(" · ", result.Select(pair => $"{pair.Key} = {XylEditRow.FormatValue(pair.Value)}")));
    }
    private void AddParameter(XylModelParameter p)
    {
        var row = new XylEditRow(p.Name, XylEditRow.FormatValue(p.DefaultValue), p.Unit, p.Description, null, MarkForm,
            r => Run(() => { RequireValidSource(); _parameterRows.Remove(r); _parameters.Children.Remove(r); MarkForm(); }));
        _parameterRows.Add(row); _parameters.Children.Add(row);
    }
    private void AddOutput(XylModelOutput o)
    {
        var row = new XylEditRow(o.Name, o.Expression, o.Unit, o.Description, o.IsBoolean, MarkForm,
            r => Run(() => { RequireValidSource(); _outputRows.Remove(r); _outputs.Children.Remove(r); MarkForm(); }));
        _outputRows.Add(row); _outputs.Children.Add(row);
    }
    private void AddDefaultParameter()
    {
        RequireValidSource(); AddParameter(new("", XylValue.FromNumber(0))); MarkForm();
    }
    private void AddDefaultOutput()
    {
        RequireValidSource(); AddOutput(new("", "0")); MarkForm();
    }
}