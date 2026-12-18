using Avalonia.Threading;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private DispatcherTimer? _previewTimer;
    private void SchedulePreview()
    {
        if (_resources is null) { _previewTimer?.Stop(); return; }
        if (_previewTimer is null)
        {
            _previewTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
            _previewTimer.Tick += (_, _) => PreviewModel();
        }
        _previewTimer.Stop(); _previewTimer.Start();
    }
    private void PreviewModel()
    {
        _previewTimer!.Stop();
        if (_resources is null || _invalid || _formDraft || HasPendingNames || (_source.Text ?? "") != _snapshot) return;
        try
        {
            var trace = _session.Evaluate(ResourcesOfModel);
            if (trace.Error is { } error) throw error;
            ShowResults(trace);
        }
        catch (Exception error) { ShowResultError(error.Message); }
        RefreshGraph();
    }
}