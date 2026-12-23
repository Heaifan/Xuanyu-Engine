using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia;
using Avalonia.Input;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentResultPlot
{
    private void OnPlotRelease(object? sender, PointerReleasedEventArgs e)
    {
        if (_drag != e.Pointer) return;
        var p = e.GetPosition(this);
        if (TryPlot(out var plot))
        {
            if (_moved && _box) ApplyBox(plot, p);
            else if (!_moved && !_box && plot.Contains(p))
            {
                int? index = IndexAt(plot, p);
                _pinned = _pinned == index ? null : index;
            }
            UpdateHover(plot, p);
        }
        EndDrag(); e.Handled = true;
    }

    private void ApplyBox(Rect plot, Point p)
    {
        if (Math.Abs(p.X - _start.X) >= 5)
            _x = _startX.Select((_start.X - plot.X) / plot.Width, (p.X - plot.X) / plot.Width, MinXSpan);
        if (!_bars && Math.Abs(p.Y - _start.Y) >= 5)
            _y = _startY.Select((plot.Bottom - _start.Y) / plot.Height, (plot.Bottom - p.Y) / plot.Height, MinYSpan);
    }

    private void EndDrag()
    {
        var pointer = _drag; _drag = null; _moved = false;
        pointer?.Capture(null); InvalidateVisual();
    }

    private void OnPlotKey(object? sender, KeyEventArgs e)
    {
        if (ShortcutBlocked(e) || !_hasValues) return;
        if (e.Key == Key.Escape)
        {
            if (_drag is not null) { _x = _startX; _y = _startY; EndDrag(); }
            _pinned = _hover = null; InvalidateVisual(); e.Handled = true; return;
        }
        if (_drag is not null) { e.Handled = true; return; }
        if (MatchesShortcut("view.fit", e)) { ResetView(); _hover = null; InvalidateVisual(); e.Handled = true; return; }
        if (e.KeyModifiers != KeyModifiers.None) return;
        switch (e.Key)
        {
            case Key.Add: case Key.OemPlus: ZoomCenter(1 / 1.2); break;
            case Key.Subtract: case Key.OemMinus: ZoomCenter(1.2); break;
            case Key.Left: _x = _x.Pan(-0.15); break;
            case Key.Right: _x = _x.Pan(0.15); break;
            default: return;
        }
        _hover = null; InvalidateVisual(); e.Handled = true;
    }
}