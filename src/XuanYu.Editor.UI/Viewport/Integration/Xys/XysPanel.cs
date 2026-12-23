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
    private XysEditDocument _document = new();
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
    private JsonObject Root => JsonNode.Parse(_document.Package.ToJson())!.AsObject();
    public Control Toolbar { get; }
    private readonly VectorAssetLibrary _assetLibrary;
    public XysPanel(VectorAssetLibrary assetLibrary)
    {
        _assetLibrary = assetLibrary; Background = EditorTheme.WindowBg;
        Toolbar = new ContentControl { Content = BuildToolbar() }; Child = BuildLayout();
        EditorJsonSourceView.BindConfirmed(_source, _timer, () =>
        {
            if (_syncing || (!_draft && _source.Text == _sourceSnapshot)) return false;
            _draft = true; Status("JSON 草稿 · Ctrl+Enter 确认"); _sourceFeedback.Text = "JSON 草稿 · Ctrl+Enter 确认"; return true;
        }, () => FlushSource(), () => { UpdateSourcePosition(); SelectFromSource(); });
        _search.TextChanged += (_, _) => RefreshResourceView();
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
    { if (_draft) throw new InvalidOperationException("请先 Ctrl+Enter 确认或放弃 JSON 草稿，避免覆盖未完成的编辑。"); }
    private void Refresh(bool source)
    {
        var root = Root;
        if (!root.ContainsKey(_section)) { _section = "properties"; _mode = 0; _resource = ""; }
        if (!root[_section]!.AsArray().Any(n => XysResourceEdits.Id(n!) == _resource))
        { _resource = ""; _field = _v2Field = ""; }
        RefreshResourceView(); RefreshRows(root); RefreshInspector(root);
        for (int i = 0; i < _modes.Length; i++)
        {
            TopToolRow.Paint(_modes[i], i == Math.Min(2, _mode));
            var content = (StackPanel)_modes[i].Content!;
            ((Avalonia.Controls.Shapes.Path)content.Children[0]).Stroke = _modes[i].Foreground;
            ((TextBlock)content.Children[1]).Foreground = _modes[i].Foreground;
        }
        if (source) { var previous = _sourceIndex; SyncSource(); NavigateSource(previous); }
        if (HasIndependentAsset) { Status(IndependentCaption()); return; }
        Status($"属性 {_document.Package.Properties.Count} · 类型 {_document.Package.Types.Count} · 组件 {_document.Package.Components.Count} · 模板 {_document.Package.Templates.Count} · " + (_path ?? "未关联文件"));
    }
    private JsonObject? Selected(JsonObject root) => _resource.Length == 0 ? null : XysResourceEdits.Resource(root, _section, _resource);
    private static string ResourceName(JsonNode node) => node["name"]!.GetValue<string>();
    private static string Entries(JsonObject node) => node["kind"]?.GetValue<string>() == "enum" ? "members" : "fields";
    private void SelectMode(int mode)
    {
        if (HasIndependentAsset)
        {
            if (_independent!.Asset.Kind != "template" || mode < 2 || mode > 4)
            { Status("独立资产请从目录树打开；实体模板可切换定义、组合结构和实例预览。"); return; }
            _section = "templates"; _resource = _independent.Asset.Id; _mode = mode;
            _field = _v2Field = _sourcePropertyKey = ""; Refresh(false); NavigateSource(); return;
        }
        string section = mode == 0 ? "properties" : mode == 1 ? "components" : "templates";
        if (_section != section) _resource = "";
        _mode = mode; _section = section; _field = _v2Field = _sourcePropertyKey = ""; Refresh(false); NavigateSource();
    }
    private void SelectResource(string section, string id, int mode)
    {
        if (TryNavigateIndependent(id)) return;
        _section = section; _resource = id; _field = _v2Field = _sourcePropertyKey = ""; _mode = mode; Refresh(false); NavigateSource();
    }
}