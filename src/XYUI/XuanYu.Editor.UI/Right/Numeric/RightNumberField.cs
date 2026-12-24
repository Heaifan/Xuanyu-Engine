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
        _changed = changed;
        _scrub = scrub;
        Height = EditorControlStyles.Height;
        Margin = compact ? new Thickness(0) : new Thickness(8, 0);
        ColumnDefinitions = new ColumnDefinitions(wide ? "74,*" : compact ? "16,*" : "22,*");
        ColumnSpacing = 4;
        var label = new TextBlock
        {
            Text = axis, FontSize = EditorFontStyles.Caption, FontFamily = EditorFontStyles.Ui,
            Foreground = EditorAxisPalette.Label(axis),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = wide ? HorizontalAlignment.Left : HorizontalAlignment.Center
        };
        _display = new TextBlock
        {
            Text = TransformNumber.Display(initial), FontSize = EditorControlStyles.FontSize,
            FontFamily = EditorFontStyles.Ui,
            Foreground = EditorTheme.TextMain,
            TextAlignment = TextAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = EditorControlStyles.Padding
        };
        _edit = new TextBox
        {
            Text = TransformNumber.Display(initial),
            FontFamily = EditorFontStyles.Ui,
            FontSize = EditorControlStyles.FontSize, MinHeight = 0, MinWidth = 0,
            Padding = EditorControlStyles.Padding,
            Background = Brushes.Transparent, Foreground = EditorTheme.TextMain,
            BorderThickness = new Thickness(0),
            TextAlignment = TextAlignment.Right,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        _surface = new Border
        {
            Height = EditorControlStyles.Height, Background = EditorTheme.InputBg,
            BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(1),
            CornerRadius = EditorControlStyles.Radius,
            ClipToBounds = true, Child = _display
        };
        Styles.Add(new Style(x => x.OfType<TextBox>()
            .Template().OfType<Border>().Name("PART_BorderElement"))
        {
            Setters =
            {
                new Setter(Border.BackgroundProperty, Brushes.Transparent),
                new Setter(Border.BorderBrushProperty, Brushes.Transparent),
                new Setter(Border.BorderThicknessProperty, new Thickness(0))
            }
        });
        ToolTip.SetTip(_surface, "单击编辑；水平拖动调整数值；Shift 精调，Ctrl 快调");
        var stepper = compact ? (Control)_surface : CreateStepper(unit);
        Grid.SetColumn(stepper, 1);
        Children.Add(label);
        Children.Add(stepper);
        WireInput();
    }
}
