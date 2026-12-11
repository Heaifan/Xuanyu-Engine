using Avalonia.Controls;
using Avalonia.Threading;
using XuanYu.Editor.Source;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private readonly Dictionary<Guid, (Border Border, int Line)> _rowViews = [];
    private string[] StepSourcePath(Guid id)
    {
        var slot = _draft.Find(id).Slot;
        string index = slot.Index.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return slot.Owner is Guid owner ? [..StepSourcePath(owner), slot.Otherwise ? "else" : "then", index] : ["steps", index];
    }
    private void LocateSource()
    {
        if (_locatingSource || _syncingSource || _active.PendingSource is not null || _selected is not Guid id ||
            !_draft.Has(id) || _sourceIndex is not { } index || index.Find([..StepSourcePath(id), "instructionId"]) is not { } range) return;
        _locatingSource = true;
        try { EditorJsonSourceView.Reveal(_json, range); }
        finally { _locatingSource = false; }
    }
    private void SourcePositionChanged()
    {
        string text = _json.Text ?? ""; int line = 1, column = 1;
        for (int i = 0; i < Math.Clamp(_json.CaretIndex, 0, text.Length); i++)
            if (text[i] == '\n') { line++; column = 1; } else column++;
        _jsonPosition.Text = $"{line:D2}:{column:D2}";
        SelectFromSource();
    }
    private void SelectFromSource()
    {
        if (_locatingSource || _syncingSource || _active.PendingSource is not null || !_json.IsKeyboardFocusWithin ||
            _json.Text != _acceptedSource || _sourceIndex is not { } index || index.At(_json.CaretIndex) is not { } range) return;
        var path = range.Path;
        for (int length = path.Length; length >= 2; length--)
        {
            if (!Guid.TryParse(index.Identity(path[..length]), out var id) || !_draft.Has(id)) continue;
            _locatingSource = true;
            try
            {
                RevealWorkflowStep(id);
            }
            finally { _locatingSource = false; }
            return;
        }
    }
    private void RevealWorkflowStep(Guid id)
    {
        if (!_rowViews.ContainsKey(id))
        {
            for (Guid? parent = _draft.Find(id).Slot.Owner; parent is Guid owner; parent = _draft.Find(owner).Slot.Owner)
                _collapsed.Remove(owner);
            RefreshRows();
        }
        if (_rowViews.TryGetValue(id, out var view))
        {
            Select(id, view.Line, view.Border, false);
            Dispatcher.UIThread.Post(() => view.Border.BringIntoView(), DispatcherPriority.Loaded);
        }
    }
}