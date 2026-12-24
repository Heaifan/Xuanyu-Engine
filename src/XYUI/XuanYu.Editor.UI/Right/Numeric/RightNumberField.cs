using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace XuanYu.Editor.UI.Right;

internal sealed partial class RightNumberField : Grid
{
    private readonly Border _surface;
    private readonly TextBlock _display;
    private readonly TextBox _edit;
    private readonly Action<float> _changed;
    private readonly Action<bool>? _scrub;
    private readonly float _step;
    private readonly string _axis;
    private readonly bool _compact;
    private float _value;
    private float _startValue;
    private double _startX;
    private bool _pressed;
    private bool _dragged;
    private bool _editing;

    public RightNumberField(string axis, float initial,
        float step, Action<float> changed, Action<bool>? scrub = null, bool wide = false, string unit = "", bool compact = false)
    {
        _value = initial;
        _step = step;
        _axis = axis;
        _compact = compact;
        _changed = changed;
        _scrub = scrub;
        (_surface, _display, _edit) = BuildLayout(axis, initial, wide, unit, compact);
        WireInput();
    }

    private Control SurfaceContent(Control content)
    {
        if (!_compact) return content;
        var contentGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("4,*") };
        contentGrid.Children.Add(new Border { Background = EditorAxisPalette.Label(_axis) });
        Grid.SetColumn(content, 1);
        contentGrid.Children.Add(content);
        return contentGrid;
    }
}
