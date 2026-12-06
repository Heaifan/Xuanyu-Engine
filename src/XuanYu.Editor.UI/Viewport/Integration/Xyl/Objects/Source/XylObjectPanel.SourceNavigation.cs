using Avalonia.Controls;
using XuanYu.Editor.Source;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private bool _locatingObjectSource;
    private JsonSourceIndex? _objectIndex;
    private void IndexObjectSource() => _objectIndex = new JsonSourceIndex(_acceptedSource);
    private void LocateObjectSource(string field = "id")
    {
        if (_sourceDraft || _syncingSource || _selected is not Guid id || _objectIndex is not { } index) return;
        string[]? path = index.Item(["objects"], id.ToString("D"), ignoreCase: true);
        if (path is null && Guid.TryParse(index.Identity([]), out var single) && single == id) path = [];
        if (path is null) return;
        if (_property is Guid property)
            path = index.Item([..path, "properties"], property.ToString("D"), ignoreCase: true);
        if (path is null || (index.Find([..path, field]) ?? index.Find(path)) is not { } range) return;
        _locatingObjectSource = true;
        try { EditorJsonSourceView.Reveal(_json, range); }
        finally { _locatingObjectSource = false; }
    }
    private void LocateObjectField(Guid id, Guid? property, string field)
    { if (_selected == id && _property == property) LocateObjectSource(field); }
    private void SelectObjectFromSource()
    {
        if (_locatingObjectSource || _syncingSource || _sourceDraft || !_json.IsKeyboardFocusWithin ||
            _json.Text != _acceptedSource || _objectIndex is not { } index || index.At(_json.CaretIndex) is not { } range) return;
        var path = range.Path;
        string[] owner = path.Length >= 2 && path[0] == "objects" ? path[..2] : [];
        if (!Guid.TryParse(index.Identity(owner), out var id)) return;
        Guid? property = path.Length >= owner.Length + 2 && path[owner.Length] == "properties" &&
            Guid.TryParse(index.Identity(path[..(owner.Length + 2)]), out var key) ? key : null;
        bool changed = _selected != id || _property != property;
        _selected = id; _property = property;
        if (property is not null) _expanded.Add(id);
        bool hidden = !_rowViews.Any(r => r.Id == id && r.Property == property);
        if (hidden)
        { if (!string.IsNullOrEmpty(_search.Text)) _search.Text = ""; else RenderRows(); }
        if (changed || hidden) { PaintRows(); Inspect(); PersistWorkspace(); }
        var row = _rowViews.FirstOrDefault(r => r.Id == id && r.Property == property).Row;
        if (row is not null) Avalonia.Threading.Dispatcher.UIThread.Post(() => row.BringIntoView(), Avalonia.Threading.DispatcherPriority.Loaded);
    }
}