using Avalonia.Controls;
using Avalonia.Threading;
using XuanYu.Editor.Source;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private readonly DispatcherTimer _modelSourceTimer = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private readonly TextBlock _modelSourceState = new() { FontSize = 11 }, _modelSourcePosition = new() { FontSize = 11 };
    private JsonSourceIndex? _modelSourceIndex;

    private Control BuildModelSourceView() => new EditorJsonSourceView(_source, _modelSourceState,
        _modelSourcePosition, "模型 JSON", () => Run(() => { FlushModelSource(); RequireClean(); Refresh(true); }),
        () => Refresh(true), Status);

    private void WireModelSource()
    {
        EditorJsonSourceView.BindConfirmed(_source, _modelSourceTimer, () =>
        {
            if (_syncing || _formDraft) return false;
            if ((_source.Text ?? "") == _sourceSnapshot)
            {
                if (_sourceInvalid) Refresh(false);
                return false;
            }
            _sourceInvalid = true; SetFormReadOnly(true);
            ModelSourceFeedback("JSON 草稿 · Ctrl+Enter 确认", false); return true;
        }, () => Run(FlushModelSource), () => { UpdateModelSourcePosition(); SelectModelFromSource(); });
        BindModelRootField(_name, "name"); BindModelRootField(_description, "description");
    }
    private void FlushModelSource()
    {
        _modelSourceTimer.Stop();
        if (_syncing || _formDraft) return;
        string text = _source.Text ?? "";
        if (text == _sourceSnapshot)
        {
            if (_sourceInvalid) Refresh(false);
            return;
        }
        try { _document.ApplySource(text); }
        catch (Exception error)
        {
            _sourceInvalid = true; SetFormReadOnly(true);
            _modelResult.Text = "JSON 草稿无效；保留上次有效模型。";
            ModelSourceFeedback("JSON 无效，保留上次有效模型：" + error.Message, true); return;
        }
        Refresh(false);
    }
    private void IndexModelSource()
    {
        _modelSourceIndex = new JsonSourceIndex(_sourceSnapshot);
        UpdateModelSourcePosition();
    }
    private void UpdateModelSourcePosition()
    {
        string text = _source.Text ?? ""; int line = 1, column = 1;
        for (int i = 0; i < Math.Clamp(_source.CaretIndex, 0, text.Length); i++)
            if (text[i] == '\n') { line++; column = 1; } else column++;
        _modelSourcePosition.Text = $"行 {line} · 列 {column} · JSON";
    }
    private void ModelSourceFeedback(string text, bool error)
    {
        _modelSourceState.Text = text;
        _modelSourceState.Foreground = error ? EditorTheme.Error : EditorTheme.TextSub;
        Status(text);
    }
}