using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private JsonObject Template(JsonObject root) => XysResourceEdits.Resource(root, "templates", _resource);
    private JsonObject Member(JsonObject root) => XysResourceEdits.Find(Template(root)["members"]!.AsArray(), _field);
    private static string DisplayJson(JsonNode? value) => value is JsonValue v && v.TryGetValue<string>(out var text) ? text : value?.ToJsonString() ?? "null";
    private void RefreshTemplateRows(JsonObject selected)
    {
        var definition = _document.Package.Templates[_resource];
        _rows.Children.Add(EntityObjectHead(definition));
        AddTemplateTabs();
        if (_mode == 4) { _field = _v2Field = ""; ShowInstantiationPreview(definition); return; }
        if (_mode == 2 && !definition.Components.Any(c => c.Component.Schema.Id == _field) ||
            _mode == 3 && !definition.Members.Any(m => m.Id == _field)) _field = _v2Field = "";
        if (_mode == 2 && _field.Length > 0 && !definition.Components.Single(c => c.Component.Schema.Id == _field).Component.Fields.ContainsKey(_v2Field)) _v2Field = "";
        if (_mode == 2) ShowComponentNodes(definition); else ShowMemberNodes(definition);
    }
    private void AddTemplateTabs()
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 0 };
        string[] labels = ["\u5B9A\u4E49", "\u7EC4\u5408\u7ED3\u6784", "\u5B9E\u4F8B\u9884\u89C8"];
        for (int i = 0; i < labels.Length; i++)
        {
            int mode = i + 2; bool active = _mode == mode;
            var button = Command(labels[i], () => SelectMode(mode));
            button.Background = Brushes.Transparent; button.BorderBrush = Brushes.Transparent;
            button.BorderThickness = new Thickness(0); button.Height = 30; button.Padding = new Thickness(EditorSpacing.Lg,0);
            button.Foreground = active ? EditorTheme.Accent : EditorTheme.TextSub;
            var line = new Border { Height = 2, Background = active ? EditorTheme.Accent : Brushes.Transparent };
            bar.Children.Add(new StackPanel { Children = { button, line } });
        }
        _rows.Children.Add(new Border { Child = bar, BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(0,0,0,1), Margin = new Thickness(0,0,0,EditorSpacing.Micro) });
    }
    private void SelectDefinitionNode(string field)
    { _field = field; _v2Field = ""; if (_mode == 3) RefreshResources(); RefreshInspector(Root); NavigateSource(); }
}