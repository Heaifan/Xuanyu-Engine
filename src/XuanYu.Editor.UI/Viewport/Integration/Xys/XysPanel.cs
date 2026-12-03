using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel : Border
{
    private readonly XysEditDocument _document = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private readonly StackPanel _resources = new(), _rows = new(), _inspector = new();
    private readonly TextBox _search = new() { PlaceholderText = "搜索名称、ID…" };
    private readonly TextBlock _status = WorkspacePanelHeader.CreateLabel(""), _heading = WorkspacePanelHeader.CreateLabel("");
    private readonly TextBlock _sourceFeedback = Hint("JSON 已同步"), _sourcePosition = Hint("行 1 · 列 1 · JSON");
    private readonly TextBox _source = new() { AcceptsReturn = true, TextWrapping = Avalonia.Media.TextWrapping.Wrap,
        FontFamily = new Avalonia.Media.FontFamily("Microsoft YaHei"), FontSize = 12 };
    private readonly Button[] _modes = new Button[3];
    private string _section = "properties", _resource = "", _field = "", _v2Field = "";
    private int _mode;
    private bool _syncing, _draft;
    private string? _path;
    private JsonObject Root => JsonNode.Parse(_document.Source)!.AsObject();
    public Control Toolbar { get; }
    private readonly VectorAssetLibrary _assetLibrary;
    public XysPanel(VectorAssetLibrary assetLibrary)
    {
        _assetLibrary = assetLibrary; Background = EditorTheme.WindowBg;
        Toolbar = BuildToolbar(); Child = BuildLayout();
        _timer.Tick += (_, _) => { _timer.Stop(); FlushSource(); };
        _source.TextChanged += (_, _) => { if (!_syncing && _source.Text != _sourceSnapshot) { _draft = true; _timer.Stop(); _timer.Start(); Status("正在解析 JSON…"); _sourceFeedback.Text = "正在解析 JSON…"; } };
        _source.PropertyChanged += (_, e) => { if (e.Property == TextBox.CaretIndexProperty || e.Property == TextBox.TextProperty) UpdateSourcePosition(); };
        _search.TextChanged += (_, _) => RefreshResources();
        AddHandler(KeyDownEvent, HandleKeys, RoutingStrategies.Tunnel); Refresh(true);
    }
    private void Status(string text) => _status.Text = "XYS · " + text;
    private void Run(Action action)
    { try { action(); } catch (Exception e) { Status(e.Message); } }
    private void Commit(Action<JsonObject> edit) => Run(() =>
    {
        RequireValidSource();
        if (_document.Edit(edit)) { Refresh(true); AutoSave(); }
    });
    private void RequireValidSource()
    { if (!FlushSource()) throw new InvalidOperationException("请先修正或放弃 JSON 草稿，避免覆盖未完成的编辑。"); }
    private void Refresh(bool source)
    {
        var root = Root;
        if (!root.ContainsKey(_section)) { _section = "properties"; _mode = 0; _resource = ""; }
        if (!root[_section]!.AsArray().Any(n => XysResourceEdits.Id(n!) == _resource))
        { _resource = ""; _field = _v2Field = ""; }
        RefreshResources(); RefreshRows(root); RefreshInspector(root);
        for (int i = 0; i < _modes.Length; i++)
        {
            TopToolRow.Paint(_modes[i], i == Math.Min(2, _mode));
            var content = (StackPanel)_modes[i].Content!;
            ((Avalonia.Controls.Shapes.Path)content.Children[0]).Stroke = _modes[i].Foreground;
            ((TextBlock)content.Children[1]).Foreground = _modes[i].Foreground;
        }
        if (source) { SyncSource(); if (!_source.IsFocused) NavigateSource(); }
        Status($"属性 {_document.Package.Properties.Count} · 类型 {_document.Package.Types.Count} · 组件 {_document.Package.Components.Count} · 模板 {_document.Package.Templates.Count} · " + (_path ?? "未关联文件"));
    }
    private JsonObject? Selected(JsonObject root) => _resource.Length == 0 ? null : XysResourceEdits.Resource(root, _section, _resource);
    private static string ResourceName(JsonNode node) => node["name"]!.GetValue<string>();
    private static string Entries(JsonObject node) => node["kind"]?.GetValue<string>() == "enum" ? "members" : "fields";
    private void NavigateSource()
    {
        if (_draft || _resource.Length == 0) return;
        string collection = _section == "templates" ? (_mode == 2 ? "components" : "members") : _section == "components" ? "properties" : "";
        if (XysSourceIndex.Find(_source.Text ?? "", _section, _resource, _field, collection) is not { } range) return;
        _source.CaretIndex = range.Start; _source.SelectionStart = range.Start; _source.SelectionEnd = range.Start + range.Length; UpdateSourcePosition();
    }
    private void SelectMode(int mode)
    {
        string section = mode == 0 ? "properties" : mode == 1 ? "components" : "templates";
        if (_section != section) _resource = "";
        _mode = mode; _section = section; _field = _v2Field = ""; Refresh(false); NavigateSource();
    }
    private void SelectResource(string section, string id, int mode)
    {
        _section = section; _resource = id; _field = _v2Field = ""; _mode = mode; Refresh(false); NavigateSource();
    }
}