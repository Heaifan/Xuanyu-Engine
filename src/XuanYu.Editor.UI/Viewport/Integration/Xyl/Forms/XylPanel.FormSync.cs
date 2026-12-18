using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private void RequireClean()
    {
        FlushModelSource();
        if (_sourceInvalid || _formDraft)
            throw new InvalidOperationException("请先修复或放弃当前草稿。");
    }
    private void MarkForm()
    {
        if (_syncing || _sourceInvalid) return;
        if ((_source.Text ?? "") != _sourceSnapshot) { FlushModelSource(); return; }
        _formDraft = true; _source.IsReadOnly = true;
        try { ApplyForm(); }
        catch (Exception error) { _modelResult.Text = "表格草稿无效；请修复后计算。"; ModelSourceFeedback("表格草稿无效：" + error.Message, true); }
    }
    private void Refresh(bool source)
    {
        _modelSourceTimer.Stop(); _activeModelRow = null;
        _syncing = true;
        try
        {
            var model = _document.Model.Definition;
            _name.Text = model.Name; _description.Text = model.Description;
            _parameterRows.Clear(); _outputRows.Clear(); _parameters.Children.Clear(); _outputs.Children.Clear();
            foreach (var p in model.Parameters) AddParameter(p);
            foreach (var o in model.Outputs) AddOutput(o);
            if (source) _source.Text = _document.Source;
            _sourceSnapshot = _source.Text ?? "";
            _formDraft = _sourceInvalid = false; _source.IsReadOnly = false; SetFormReadOnly(false);
        }
        finally { _syncing = false; }
        IndexModelSource(); RefreshModelViews();
        if (!source && _source.IsKeyboardFocusWithin) SelectModelFromSource();
        else RestoreModelSelection();
        ModelSourceFeedback("模型已同步 · " + _document.Model.Definition.Name, false);
    }
    private void SetFormReadOnly(bool value)
    {
        _name.IsReadOnly = _description.IsReadOnly = value;
        foreach (var row in _parameterRows.Concat(_outputRows)) row.SetReadOnly(value);
    }
}