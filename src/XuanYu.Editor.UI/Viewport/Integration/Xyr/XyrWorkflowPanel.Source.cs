using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using XuanYu.Editor.Xyr;
using XuanYu.Editor.Source;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private readonly TextBox _json = new() { AcceptsReturn = true, AcceptsTab = true };
    private readonly TextBlock _jsonState = new(), _jsonPosition = new();
    private readonly DispatcherTimer _sourceTimer = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private IReadOnlyList<XyrWorkflowStep>? _sourceSteps;
    private string _acceptedSource = "";
    private JsonSourceIndex? _sourceIndex;
    private bool _syncingSource, _locatingSource;

    private Control BuildSource()
    {
        var view = new EditorJsonSourceView(_json, _jsonState, _jsonPosition, "机制源码",
            () => Run(() => { RequireSourceClean(); RestoreDocumentSource(); }),
            () => { _active.PendingSource = null; RestoreDocumentSource(); RefreshAssetHeading(); }, Notice);
        EditorJsonSourceView.BindLive(_json, _sourceTimer, SourceChanged, () => ApplySource(), SourcePositionChanged);
        var grid = new Grid { RowDefinitions = new("*,Auto") };
        grid.Children.Add(view);
        var apply = new Button { HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, Margin = new Thickness(6) };
        EditorToolStyles.Configure(apply, "应用 JSON", "M2 2H14V14H2Z M4 8L7 11L12 5");
        apply.Click += (_, _) => Run(() => { RequireSourceClean(); Notice("JSON 已同步。"); });
        Grid.SetRow(apply, 1); grid.Children.Add(apply); return grid;
    }
    private bool SourceChanged()
    {
        if (_syncingSource) return false;
        string source = _json.Text ?? "";
        _active.PendingSource = source == _acceptedSource ? null : source;
        PaintSourceState(_active.PendingSource is null ? "JSON 已同步" : "正在解析 JSON…", false);
        RefreshAssetHeading(); return _active.PendingSource is not null;
    }
    private bool ApplySource()
    {
        _sourceTimer.Stop();
        string text = _json.Text ?? "";
        if (text == _acceptedSource)
        { _active.PendingSource = null; PaintSourceState("JSON 已同步", false); RefreshAssetHeading(); return true; }
        _active.PendingSource = text;
        try { _draft.ApplySource(text); }
        catch (Exception error)
        { PaintSourceState("JSON 无效 · 保留有效工作流：" + error.Message, true); RefreshAssetHeading(); return false; }
        _acceptedSource = text; _sourceSteps = _draft.Steps; _active.PendingSource = null;
        _sourceIndex = new JsonSourceIndex(text);
        PaintSourceState("JSON 已同步", false); RefreshEditor(); SelectFromSource(); return true;
    }
    private void RequireSourceClean()
    {
        if ((_active.PendingSource is not null || (_json.Text ?? "") != _acceptedSource) && !ApplySource())
            throw new InvalidOperationException("请先修正或放弃无效 JSON 草稿。");
    }
    private void SyncSourceIfChanged()
    {
        if (_active.PendingSource is null && !ReferenceEquals(_sourceSteps, _draft.Steps)) RestoreDocumentSource();
    }
    private void RestoreDocumentSource()
    {
        _sourceTimer.Stop(); _syncingSource = true;
        try
        {
            _sourceSteps = _draft.Steps; _acceptedSource = XyrWorkflowJson.SerializeDraft(_draft.Steps);
            _sourceIndex = new JsonSourceIndex(_acceptedSource);
            _json.Text = _active.PendingSource ?? _acceptedSource;
        }
        finally { _syncingSource = false; }
        PaintSourceState(_active.PendingSource is null ? "JSON 已同步" : "未应用 JSON 草稿 · 请修正或放弃", _active.PendingSource is not null);
        if (_active.PendingSource is null) LocateSource();
    }
    private void PaintSourceState(string message, bool error)
    {
        _jsonState.Text = message; _jsonState.Foreground = error ? EditorTheme.Error : EditorTheme.TextSub;
        bool clean = _active.PendingSource is null;
        // 无效源码保留时不能同时修改另一份 GUI 数据。
        _workflowScroll.IsEnabled = _palette.IsEnabled = _inspector.IsEnabled = clean;
    }
}