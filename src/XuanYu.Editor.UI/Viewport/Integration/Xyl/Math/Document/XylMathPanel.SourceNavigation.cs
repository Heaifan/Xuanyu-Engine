using Avalonia.Controls;
using Avalonia.Threading;
using XuanYu.Editor.Source;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private JsonSourceIndex? _sourceIndex;
    private XylEditRow? _selectedRow;
    private string? _selectedField;
    private bool _revealing;
    private bool SourceReady => !_syncing && !_invalid && !_formDraft && (_source.Text ?? "") == _snapshot;
    private void IndexSource() => _sourceIndex = new JsonSourceIndex(_snapshot);
    private void BindRoot(TextBox box, string field) => box.GotFocus += (_, _) =>
    {
        if (SourceReady && _sourceIndex?.Find(field) is { } range) Reveal(range);
    };
    private void SelectRow(XylEditRow row, string collection, string field)
    {
        if (_syncing || _revealing) return;
        bool changed = _selectedRow != row; _selectedRow = row; _selectedField = field; PaintRows();
        if (changed) UpdateMathInspector();
        SelectGraphSymbol(row.Identifier, collection == "inputs");
        if (!SourceReady || _sourceIndex is null) return;
        string key = field == "defaultValue" ? "value" : field;
        var range = _sourceIndex.Find(collection, row.Identifier, key) ?? _sourceIndex.Find(collection, row.Identifier);
        if (range is not null) Reveal(range);
    }
    private void Reveal(JsonSourceRange range)
    {
        _revealing = true;
        try { EditorJsonSourceView.Reveal(_source, range); }
        finally { _revealing = false; }
    }
    private void SelectFromSource()
    {
        if (_revealing || !SourceReady || !_source.IsKeyboardFocusWithin || _sourceIndex is null) return;
        var range = _sourceIndex.At(_source.CaretIndex);
        if (range is null || range.Path.Length < 2) { _selectedRow = null; PaintRows(); UpdateMathInspector(); SetGraphSelection(null, false); return; }
        var path = range.Path;
        var rows = path[0] == "inputs" ? _inputs : path[0] == "formulas" ? _formulas : null;
        _selectedRow = rows?.FirstOrDefault(r => r.Identifier == path[1]);
        _selectedField = path.Length > 2 ? path[2] == "value" ? "defaultValue" : path[2] : path[0] == "inputs" ? "defaultValue" : "expression";
        PaintRows(); UpdateMathInspector();
        SelectGraphPath(path, range.Scalar);
        if (!_showGraph && _selectedRow is { } selected) { SetSection(_inputs.Contains(selected) ? 0 : 1); }
        if (!_showGraph && _selectedRow is { } selectedRow) Dispatcher.UIThread.Post(() => selectedRow.BringIntoView(), DispatcherPriority.Loaded);
    }
    private void PaintRows()
    {
        foreach (var rows in new[] { _inputs, _formulas })
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i]; bool selected = row == _selectedRow;
                row.PaintSelection(selected, selected ? _selectedField : null);
                if (!selected) row.Background = i % 2 == 0 ? EditorTheme.PanelBg : XylExperimentPalette.Zebra;
            }
    }
    private void RestoreRowSelection()
    {
        if (_selectedRow is { } row && (_inputs.Contains(row) || _formulas.Contains(row)))
            SelectRow(row, _inputs.Contains(row) ? "inputs" : "formulas", _selectedField ?? "name");
    }
}