using Avalonia;
using Avalonia.Controls;
using XuanYu.Editor.Xyl;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private Guid? _experimentAssetId;
    private XylExperimentSessionState? _savedExperimentState;
    private XylExperimentLayout? _savedExperimentLayout;
    private XuanYu.Core.Xyl.XylExperimentResult? _savedExperimentResult;
    private long _savedHistoryRevision;

    internal bool HasPendingEdits => _running is not null || _localModelEditor is not null ||
        _localObjectEditor is not null || _sourceInvalid || _sourceTimer.IsEnabled ||
        (_sourceEditor.Text ?? "") != _sourceSnapshot || !ReferenceEquals(_savedExperimentState, _session.State) ||
        !ReferenceEquals(_savedExperimentResult, _session.Result) || _savedHistoryRevision != _history.Revision || SettingsChanged() ||
        (_experimentAssetId.HasValue && !SameLayout(_savedExperimentLayout, CaptureExperimentLayout()));

    private bool SettingsChanged() => _seed.Text != _session.State.Seed.ToString() ||
        _repeats.Text != _session.State.Repetitions.ToString() || _budget.Text != _session.State.MaxRuns.ToString();

    private static bool SameLayout(XylExperimentLayout? a, XylExperimentLayout b) => a is not null &&
        a.Nodes == b.Nodes && a.Mode == b.Mode && Math.Abs(a.TableRatio - b.TableRatio) < .01 && Math.Abs(a.GraphRatio - b.GraphRatio) < .01 &&
        a.Positions.SequenceEqual(b.Positions);

    private void MarkExperimentSaved(Guid? id)
    {
        _experimentAssetId = id;
        _savedExperimentState = _session.State;
        _savedExperimentResult = _session.Result;
        _savedHistoryRevision = _history.Revision;
        _savedExperimentLayout = CaptureExperimentLayout(captureRatio: false);
    }
}