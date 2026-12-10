using Avalonia.Controls.Primitives;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed class EditorTimelineScroll : ScrollBar
{
    private bool _syncing;
    public event Action<double>? PositionChanged;

    public EditorTimelineScroll()
    {
        Orientation = Orientation.Horizontal;
        Height = EditorContainerStyles.ScrollBarSize;
        SmallChange = .02;
        LargeChange = .15;
        ValueChanged += (_, _) => { if (!_syncing) PositionChanged?.Invoke(Value); };
    }

    public void Refresh(double start, double span, double extent)
    {
        _syncing = true;
        try
        {
            double available = Math.Max(0, extent - span);
            Maximum = available > 0 ? 1 : 0;
            ViewportSize = available > 0 ? span / available : 1;
            Value = available > 0 ? Math.Clamp(start / available, 0, 1) : 0;
        }
        finally { _syncing = false; }
    }
}