using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using XuanYu.Editor.Source;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private readonly EditorSourceCore _sourceEditor = new();
    private readonly DispatcherTimer _sourceTimer = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private readonly TextBlock _sourceFeedback = new()
    {
        FontSize = EditorFontStyles.Caption,
        FontFamily = EditorFontStyles.Ui
    };
    private readonly TextBlock _sourcePosition = new()
    {
        FontSize = EditorFontStyles.Caption,
        FontFamily = EditorFontStyles.Ui
    };
    private string _sourceSnapshot = "";
    private bool _sourceSyncing, _sourceInvalid;

    private Control BuildSourceEditor()
    {
        SyncSourceFromSession();
        _sourceEditor.BindLive(_sourceTimer, () =>
        {
            if (_sourceSyncing || (_sourceEditor.Text ?? "") == _sourceSnapshot) return false;
            _sourceFeedback.Text = "JSON 草稿 · 正在校验…";
            return true;
        }, ApplySourceDraft, UpdateSourcePosition);
        var view = _sourceEditor.BuildView(_sourceFeedback, _sourcePosition, FormatSourceDraft, DiscardSourceDraft, _status);
        view.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if ((e.KeyModifiers & KeyModifiers.Control) == 0) return;
            if (e.Key == Key.S)
            {
                e.Handled = true;
                Run(() => SaveExperiment((e.KeyModifiers & KeyModifiers.Shift) != 0));
            }
            else if (e.Key == Key.Z && !_sourceEditor.CanUndo)
            {
                e.Handled = true;
                Run(() => Edit(() => _session.History(false)));
            }
            else if (e.Key == Key.Y && !_sourceEditor.CanRedo)
            {
                e.Handled = true;
                Run(() => Edit(() => _session.History(true)));
            }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        return view;
    }

    private void SyncSourceFromSession()
    {
        _sourceTimer.Stop();
        _sourceSyncing = true;
        try
        {
            _sourceSnapshot = XylExperimentConfigurationJson.Serialize(_session.State);
            _sourceEditor.Text = _sourceSnapshot;
            _sourceInvalid = false;
            _sourceFeedback.Text = "JSON 已同步";
            _sourceFeedback.Foreground = EditorTheme.TextSub;
        }
        finally { _sourceSyncing = false; }
        UpdateSourcePosition();
    }

    private void ApplySourceDraft()
    {
        _sourceTimer.Stop();
        if (_sourceSyncing || (_sourceEditor.Text ?? "") == _sourceSnapshot) return;
        try
        {
            _session.ApplySource(_sourceEditor.Text ?? "");
            SyncSourceFromSession();
            Refresh();
            AutoSaveExperiment();
        }
        catch (Exception error)
        {
            _sourceInvalid = true;
            _sourceFeedback.Text = "JSON 无效 · 保留上次有效配置";
            _sourceFeedback.Foreground = EditorTheme.Error;
            _status(error.Message);
        }
    }

    private void UpdateSourcePosition() =>
        _sourcePosition.Text = _sourceEditor.PositionLabel();
}
