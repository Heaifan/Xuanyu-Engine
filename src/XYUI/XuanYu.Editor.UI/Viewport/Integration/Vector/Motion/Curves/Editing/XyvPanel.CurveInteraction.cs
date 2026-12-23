namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private void ConfigureCurveEditing()
    {
        _curveView.CanEditCurve = () => !SourceDirty && _playback is not null;
        _curveView.PreviewSpline = (source, segment, spline) => _playback!.PreviewCurveSpline(source, segment, spline);
        _curveView.SplineEdited += (source, segment, spline) => Run(() => CommitInterpolation(source,
            () => _document.SetAnimationSpline(source, segment, spline)));
        _curveView.BatchSelection = () => _animationTracks.Selection;
        _curveView.BatchRange = selection => _playback!.GetCurveMoveRange(selection);
        _curveView.PreviewBatch = (selection, delta) => _playback!.PreviewCurveMove(selection, delta);
        _curveView.BatchEdited += (delta, anchor) => Run(() => MoveKeys(delta, anchor));
    }
}