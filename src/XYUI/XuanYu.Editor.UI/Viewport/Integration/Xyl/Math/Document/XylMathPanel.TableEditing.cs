using Avalonia;
using Avalonia.Controls;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private bool HasPendingNames => _rowNames.Keys.Any(r => r.HasPendingFields) ||
        (_mathName.Text ?? "") != _session.Definition.Name || (_mathDescription.Text ?? "") != _session.Definition.Description;
    private void AddRow(bool formula)
    {
        RequireSource(); var model = _session.Definition;
        var names = model.Inputs.Select(p => p.Name).Concat(model.Formulas.Select(f => f.Name)).ToHashSet(StringComparer.Ordinal);
        string prefix = formula ? "y" : "x"; int i = 1;
        while (names.Contains(prefix + i)) i++;
        string name = prefix + i;
        CreateRow(formula, name, "0", "", "", formula ? false : null);
        ApplyTable();
    }
    private void RemoveRow(XylEditRow row, bool formula)
    {
        if (_invalid) throw new InvalidOperationException("请先修复 JSON 草稿。");
        if (!_formDraft) RequireSource();
        if (!(formula ? _formulas : _inputs).Remove(row)) return;
        (formula ? _formulaRows : _inputRows).Children.Remove(row); _rowNames.Remove(row);
        ApplyTable();
    }
    private void ApplyTable()
    {
        if (_syncing || _invalid) return;
        if (!_formDraft && (_source.Text ?? "") != _snapshot) return;
        try
        {
            var rows = _inputs.Concat(_formulas).ToArray();
            var namesByOld = rows.ToDictionary(r => _rowNames[r], r => r.Identifier, StringComparer.Ordinal);
            var outputs = _session.Definition.Outputs.Where(namesByOld.ContainsKey).Select(o => namesByOld[o]).ToArray();
            var renames = namesByOld.Where(p => p.Key != p.Value).ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);
            bool namesChanged = rows.Any(r => _rowNames[r] != r.Identifier) ||
                !_session.Definition.Inputs.Select(p => p.Name).SequenceEqual(_inputs.Select(r => r.Identifier)) ||
                !_session.Definition.Formulas.Select(f => f.Name).SequenceEqual(_formulas.Select(r => r.Identifier));
            bool changed = _session.ApplyTable(_mathName.Text ?? "", _mathDescription.Text ?? "",
                _inputs.Select(r => r.Snapshot()), _formulas.Select(r => r.Snapshot()), outputs, renames);
            if (changed) ApplyGraphRenames();
            _syncing = true;
            try
            {
                foreach (var row in rows) _rowNames[row] = row.Identifier;
                if (renames.Count > 0)
                    foreach (var row in _formulas) row.SetExpression(_session.Definition.Formulas.Single(f => f.Name == row.Identifier).Expression);
                foreach (var row in rows) row.AcceptName();
            }
            finally { _syncing = false; }
            SyncTableSource(changed);
            if (namesChanged) RefreshOutputs();
        }
        catch (Exception error)
        {
            _formDraft = true; _source.IsReadOnly = true;
            ShowResultError("表格草稿无效，请修复或放弃。"); RefreshGraph(); Feedback(error.Message, true);
        }
    }
    private void SyncTableSource(bool changed)
    {
        bool recovered = _formDraft;
        _timer.Stop(); _syncing = true;
        try
        {
            if (changed) _source.Text = _session.Source;
            _snapshot = _source.Text ?? ""; _formDraft = false; _source.IsReadOnly = false;
        }
        finally { _syncing = false; }
        if (changed || recovered) ClearResults();
        RefreshGraph(); IndexSource(); RestoreRowSelection(); UpdatePosition(); ReportModelSave();
    }
    private void RefreshOutputs()
    {
        _outputRows.Children.Clear(); var model = _session.Definition;
        foreach (string name in model.Inputs.Select(p => p.Name).Concat(model.Formulas.Select(f => f.Name)))
        {
            var check = new CheckBox { Content = name, IsChecked = model.Outputs.Contains(name), Margin = new Thickness(EditorSpacing.Md, 0) };
            check.Click += (_, _) => Run(() =>
            {
                try
                {
                    RequireSource(); var current = _session.Definition;
                    var outputs = current.Outputs.Where(o => o != name).ToList();
                    if (check.IsChecked == true) outputs.Add(name);
                    bool changed = _session.ApplyDefinition(current with { Outputs = outputs });
                    SyncTableSource(changed);
                }
                catch { check.IsChecked = _session.Definition.Outputs.Contains(name); throw; }
            });
            _outputRows.Children.Add(check);
        }
    }
}