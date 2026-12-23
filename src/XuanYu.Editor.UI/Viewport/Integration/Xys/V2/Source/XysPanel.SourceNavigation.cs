using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using XuanYu.Editor.Source;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private bool _locatingSource;
    private string _sourcePropertyKey = "";
    private JsonSourceIndex? _sourceIndex;
    private void IndexSource() => _sourceIndex = new JsonSourceIndex(_sourceSnapshot);
    private void NavigateSource() => NavigateSource(null);
    private void NavigateSource(JsonSourceIndex? previous)
    {
        if (_draft || _syncing || _resource.Length == 0 || _sourceIndex is not { } index) return;
        string[]? path = HasIndependentAsset ? ["definition"] : index.Item([_section], _resource);
        if (path is null) return;
        string collection = _section switch
        {
            "templates" => _mode == 2 ? "components" : "members", "components" => "properties",
            "types" => index.Find([..path, "fields"]) is null ? "members" : "fields", _ => ""
        };
        if (_field.Length > 0 && collection.Length > 0)
            path = index.Item([..path, collection], _field, collection is "components" or "properties" ? "ref" : "id") ?? path;
        if (_mode == 2 && _v2Field.Length > 0 && index.Find([..path, "values", _v2Field]) is not null)
            path = [..path, "values", _v2Field];
        var changed = previous is null ? null : index.Changed(previous, path);
        int keyIndex = HasIndependentAsset ? 1 : 2;
        if (_section == "properties" && changed is not null && changed.Path.Length > keyIndex) _sourcePropertyKey = changed.Path[keyIndex];
        var range = changed ?? index.Find([..path, "id"]) ?? index.Find([..path, "ref"]) ?? index.Find(path);
        if (range is null) return;
        RevealSourceRange(range);
        PaintSourceProperty();
    }
    private void SelectFromSource()
    {
        if (_locatingSource || _draft || _syncing || !_source.IsKeyboardFocusWithin || _source.Text != _sourceSnapshot ||
            _sourceIndex is not { } index || index.At(_source.CaretIndex) is not { } range) return;
        string[] path = range.Path;
        if (HasIndependentAsset)
        {
            if (_section == "properties" && path.Length >= 2 && path[0] == "definition")
            { _sourcePropertyKey = path[1]; PaintSourceProperty(true); }
            return;
        }
        if (path.Length < 2 || path[0] is not ("types" or "properties" or "components" or "templates")) return;
        string section = path[0], resource = index.Identity(path[..2]) ?? "";
        if (resource.Length == 0) return;
        int mode = section switch { "components" => 1, "templates" => _document.Package.Templates[resource].Members.Count > 0 ? 3 : 2, _ => 0 };
        string field = "", value = "";
        if (path.Length >= 4 && path[2] is "fields" or "members" or "properties" or "components")
        {
            field = index.Identity(path[..4], path[2] is "properties" or "components" ? "ref" : "id") ?? "";
            if (section == "templates" && path[2] == "components")
            { mode = 2; if (path.Length >= 6 && path[4] == "values") value = path[5]; }
            else if (section == "templates" && path[2] == "members") mode = 3;
        }
        _sourcePropertyKey = section == "properties" && path.Length >= 3 ? path[2] : "";
        if ((_section, _resource, _mode, _field, _v2Field) == (section, resource, mode, field, value))
        { PaintSourceProperty(true); return; }
        _section = section; _resource = resource; _mode = mode; _field = field; _v2Field = value;
        if (!string.IsNullOrEmpty(_search.Text)) _search.Text = "";
        if (_treeFolds.TryGetValue("resources", out var folders))
        { folders.Remove(section); folders.Remove(mode == 3 ? "composite" : "base"); folders.Remove(resource); }
        if (_treeFolds.TryGetValue($"main/{resource}/definition", out var components)) { components.Remove(""); components.Remove(field); }
        if (_treeFolds.TryGetValue($"main/{resource}/assembly", out var members)) members.Remove("");
        Refresh(false);
        PaintSourceProperty(true);
        string resourceRow = section == "templates" && mode == 3 && field.Length > 0 ? resource + "/" + field : resource;
        Dispatcher.UIThread.Post(() => _resources.GetVisualDescendants().OfType<Control>()
            .FirstOrDefault(c => Equals(c.Tag, resourceRow))?.BringIntoView(), DispatcherPriority.Loaded);
        string selected = value.Length > 0 ? field + "/" + value : field;
        if (selected.Length > 0) Dispatcher.UIThread.Post(() =>
            _rows.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => Equals(c.Tag, selected) ||
                Avalonia.Automation.AutomationProperties.GetName(c) == selected)?.BringIntoView(), DispatcherPriority.Loaded);
    }
    private void RevealSourceRange(JsonSourceRange range)
    {
        _locatingSource = true;
        try { EditorJsonSourceView.Reveal(_source, range); }
        finally { _locatingSource = false; }
    }
}