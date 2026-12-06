using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel : Border
{
    private readonly XylEditDocument _document = new();
    private readonly ContentControl _resourceDock = new();
    private readonly StackPanel _parameters = new() { Spacing = 6 }, _outputs = new() { Spacing = 6 };
    private readonly TextBox _name = new(), _description = new();
    private readonly TextBox _source = new() { AcceptsReturn = true, AcceptsTab = true,
        FontFamily = new FontFamily("Microsoft YaHei"), FontSize = 12, TextWrapping = TextWrapping.NoWrap };
    private readonly TextBlock _status = WorkspacePanelHeader.CreateLabel("");
    private readonly List<XylEditRow> _parameterRows = [], _outputRows = [];
    private bool _syncing, _formDraft, _sourceInvalid;
    private string _sourceSnapshot = "";
    public Control Toolbar { get; }

    public XylPanel()
    {
        Background = EditorTheme.WindowBg;
        Toolbar = BuildToolbar(); Child = BuildLayout();
        _name.TextChanged += (_, _) => { if (_name.Text != _document.Model.Definition.Name) MarkForm(); };
        _description.TextChanged += (_, _) => { if (_description.Text != _document.Model.Definition.Description) MarkForm(); };
        _source.TextChanged += (_, _) => OnSourceChanged();
        AddHandler(KeyDownEvent, OnKeys, RoutingStrategies.Tunnel);
        Refresh(true);
    }
    internal void SetResourceDock(Control? dock) => _resourceDock.Content = dock;
    private void Status(string text) => _status.Text = "XYL · " + text;
    private void Run(Action action)
    {
        try { action(); } catch (Exception error) { Status(error.Message); }
    }
    private void RequireClean()
    {
        if (_sourceInvalid || _formDraft)
            throw new InvalidOperationException("请先应用或放弃当前草稿。");
    }
    private void MarkForm()
    {
        if (_syncing || _sourceInvalid) return;
        _formDraft = true; _source.IsReadOnly = true; Status("表单草稿：应用后同步 JSON。");
    }
    private void Refresh(bool source)
    {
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
        Status("模型已同步 · " + _document.Model.Definition.Name);
    }
    private void SetFormReadOnly(bool value)
    {
        _name.IsReadOnly = _description.IsReadOnly = value;
        foreach (var row in _parameterRows.Concat(_outputRows)) row.SetReadOnly(value);
    }
    private void OnKeys(object? sender, KeyEventArgs e)
    {
        if ((e.KeyModifiers & KeyModifiers.Control) == 0) return;
        if (e.Key == Key.Z) { e.Handled = true; Run(() => History((e.KeyModifiers & KeyModifiers.Shift) != 0)); }
        else if (e.Key == Key.Y) { e.Handled = true; Run(() => History(true)); }
    }
}