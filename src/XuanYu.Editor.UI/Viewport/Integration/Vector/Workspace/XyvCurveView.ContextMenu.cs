using Avalonia;
using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCurveView
{
    public bool SnapSeconds { get; set; }
    public event Action<Control>? MenuRequested;
    private void RequestKeyMenu(Point p)
    {
        if (_splineDrag is not null || _batchDrag is not null || _keyDrag is not null || _curveScrub || _pan is not null) return;
        if (HitCurveKey(p) is { } hit)
        { KeySelected?.Invoke(hit.Source, hit.Seconds, false); Seek?.Invoke(hit.Seconds); }
        else SeekCurve(p.X);
        MenuRequested?.Invoke(this);
    }
}