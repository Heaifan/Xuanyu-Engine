using XuanYu.Editor.Timeline;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCurveView
{
    public void FollowPlayback(double seconds)
    {
        if (_timeSpan >= _duration)
        {
            RevealTime(seconds);
            return;
        }
        double start = EditorTimelineFollow.CenteredStart(seconds, _timeSpan, _duration - _timeSpan);
        if (start == _time) return;
        _time = start;
        InvalidateVisual();
    }
}