using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private XylModelSourceSelection? _modelSelection;
    private XylEditRow? _activeModelRow;
    private bool _locatingModelSource;
    private bool ModelSourceReady => !_syncing && !_sourceInvalid && !_formDraft &&
        (_source.Text ?? "") == _sourceSnapshot && _modelSourceIndex is not null;

    private void BindModelRootField(TextBox field, string key)
    {
        field.GotFocus += (_, _) => SelectModelItem(XylModelSourceSelection.Root(key));
        field.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        { if (e.GetCurrentPoint(field).Properties.IsLeftButtonPressed) SelectModelItem(XylModelSourceSelection.Root(key)); },
            RoutingStrategies.Tunnel, true);
    }
    private void BindModelRow(XylEditRow row, string collection) => row.BindSelection(field =>
        SelectModelItem(new(collection, row.Identifier, field), row));

    private void SelectModelItem(XylModelSourceSelection selection, XylEditRow? row = null)
    {
        if (_syncing || _locatingModelSource) return;
        _modelSelection = selection; _activeModelRow = row; PaintModelSelection();
        if (!ModelSourceReady || selection.Find(_modelSourceIndex!) is not { } range) return;
        _locatingModelSource = true;
        try { EditorJsonSourceView.Reveal(_source, range); }
        finally { _locatingModelSource = false; }
    }
    private void SelectModelFromSource()
    {
        if (_locatingModelSource || !ModelSourceReady || !_source.IsKeyboardFocusWithin) return;
        _modelSelection = XylModelSourceSelection.At(_modelSourceIndex!, _source.CaretIndex);
        PaintModelSelection(); ScrollModelSelection();
    }
    private void RestoreModelSelection()
    {
        if (_activeModelRow is { } row && _modelSelection is { } selection)
        {
            var rows = selection.Collection == "parameters" ? _parameterRows : _outputRows;
            if (rows.Contains(row)) _modelSelection = selection with { Name = row.Identifier };
        }
        if (_modelSelection is { } current && current.Find(_modelSourceIndex!) is not null)
        {
            if (!_source.IsKeyboardFocusWithin) SelectModelItem(current);
            else PaintModelSelection();
        }
        else { _modelSelection = null; PaintModelSelection(); }
    }
    private void PaintModelSelection()
    {
        _activeModelRow = null;
        PaintModelRows(_parameterRows, "parameters"); PaintModelRows(_outputRows, "outputs");
        PaintRootField(_name, "name"); PaintRootField(_description, "description"); PaintPreviewNodes();
    }
    private void PaintModelRows(List<XylEditRow> rows, string collection)
    {
        foreach (var row in rows)
        {
            bool selected = _modelSelection is { } key && key.Collection == collection && key.Name == row.Identifier;
            row.PaintSelection(selected, selected ? _modelSelection!.Field : null);
            if (selected) _activeModelRow = row;
        }
    }
    private void PaintRootField(TextBox field, string key)
    {
        if (_modelSelection == XylModelSourceSelection.Root(key)) field.BorderBrush = EditorTheme.Accent;
        else field.ClearValue(TemplatedControl.BorderBrushProperty);
    }
    private void ScrollModelSelection()
    {
        if (_showNodes)
        {
            Dispatcher.UIThread.Post(() =>
            { if (_showNodes && SelectedPreviewNode() is { } node) _nodeCanvas.Reveal(node); }, DispatcherPriority.Loaded);
            return;
        }
        Control? target = _activeModelRow;
        if (_modelSelection is { Collection: "", Field: var field })
            target = field == "name" ? _name : _description;
        if (target is not null) Dispatcher.UIThread.Post(() => target.BringIntoView(), DispatcherPriority.Loaded);
    }
}