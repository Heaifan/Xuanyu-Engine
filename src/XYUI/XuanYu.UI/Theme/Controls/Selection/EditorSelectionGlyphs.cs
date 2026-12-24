using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Styling;
using Path = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

internal static class EditorSelectionGlyphs
{
    private const string Down = "M0 2 L0.8 1.2 L4 4.4 L7.2 1.2 L8 2 L4 6 Z";
    private const string Right = "M2 0 L1.2 0.8 L4.4 4 L1.2 7.2 L2 8 L6 4 Z";
    private const double DropDownSize = 12;

    internal static PathIcon CreateDropDownIcon() => new()
    {
        Data = Geometry.Parse(Down), Width = DropDownSize, Height = DropDownSize,
        Foreground = EditorTheme.TextSub, IsHitTestVisible = false
    };

    internal static void Install(Application app)
    {
        var r = app.Resources;
        r["RadioButtonMinHeight"] = 24d;
        r["RadioButtonOuterEllipseStroke"] = EditorTheme.Border;
        r["RadioButtonOuterEllipseCheckedStroke"] = EditorTheme.Accent;
        r["RadioButtonOuterEllipseCheckedFill"] = EditorTheme.AccentSoft;
        r["RadioButtonCheckGlyphFill"] = EditorTheme.Accent;
        r["RadioButtonCheckGlyphStroke"] = EditorTheme.Accent;
        r["SliderTrackThemeHeight"] = 4d;
        r["SliderHorizontalThumbWidth"] = 12d;
        r["SliderHorizontalThumbHeight"] = 12d;
        r["SliderVerticalThumbWidth"] = 12d;
        r["SliderVerticalThumbHeight"] = 12d;
        r["SliderThumbCornerRadius"] = new CornerRadius(6);
        r["SliderTrackFill"] = EditorTheme.Border;
        r["SliderTrackValueFill"] = EditorTheme.Accent;
        r["SliderThumbBackground"] = EditorTheme.Accent;
        r["ToggleSwitchPreContentMargin"] = new GridLength(4);
        r["ToggleSwitchPostContentMargin"] = new GridLength(4);
        r["ToggleSwitchFillOn"] = EditorTheme.Accent;
        r["ToggleSwitchStrokeOn"] = EditorTheme.Accent;
        app.Styles.Add(new Style(s => s.OfType<ComboBox>().Template()
            .OfType<PathIcon>().Name("DropDownGlyph"))
        {
            Setters = { new Setter(PathIcon.DataProperty, Geometry.Parse(Down)),
                new Setter(PathIcon.WidthProperty, DropDownSize), new Setter(PathIcon.HeightProperty, DropDownSize) }
        });
        // Fluent 的树箭头使用填充路径；保留原有 ToggleButton 与展开绑定。
        app.Styles.Add(new Style(s => s.OfType<ToggleButton>().Name("PART_ExpandCollapseChevron")
            .Template().OfType<Path>().Name("ChevronPath"))
        {
            Setters = { new Setter(Path.DataProperty, Geometry.Parse(Right)),
                new Setter(Path.WidthProperty, 8d), new Setter(Path.HeightProperty, 8d) }
        });
        app.Styles.Add(new Style(s => s.OfType<ToggleButton>().Name("PART_ExpandCollapseChevron")
            .Class(":checked").Template().OfType<Path>().Name("ChevronPath"))
        {
            Setters = { new Setter(Path.DataProperty, Geometry.Parse(Down)) }
        });
        app.Styles.Add(new Style(s => s.OfType<RadioButton>())
        {
            Setters = { new Setter(RadioButton.MinHeightProperty, 24d),
                new Setter(RadioButton.FontFamilyProperty, EditorFontStyles.Ui),
                new Setter(RadioButton.FontSizeProperty, EditorControlStyles.FontSize),
                new Setter(RadioButton.PaddingProperty, new Thickness(2, 0)),
                new Setter(RadioButton.VerticalContentAlignmentProperty, Avalonia.Layout.VerticalAlignment.Center) }
        });
        app.Styles.Add(new Style(s => s.OfType<ToggleSwitch>())
        {
            Setters = { new Setter(ToggleSwitch.MinHeightProperty, 24d),
                new Setter(ToggleSwitch.FontFamilyProperty, EditorFontStyles.Ui),
                new Setter(ToggleSwitch.FontSizeProperty, EditorControlStyles.FontSize),
                new Setter(ToggleSwitch.PaddingProperty, new Thickness(2, 0)),
                new Setter(ToggleSwitch.VerticalContentAlignmentProperty, Avalonia.Layout.VerticalAlignment.Center) }
        });
        TemplatedControl.TemplateAppliedEvent.AddClassHandler<RadioButton>(ResizeRadio);
        TemplatedControl.TemplateAppliedEvent.AddClassHandler<ToggleSwitch>(ResizeSwitch);
    }

    private static void ResizeRadio(RadioButton _, TemplateAppliedEventArgs e)
    {
        foreach (string name in new[] { "OuterEllipse", "CheckOuterEllipse", "CheckGlyph" })
            if (e.NameScope.Find<Ellipse>(name) is { } part)
                part.Width = part.Height = name == "CheckGlyph" ? 5d : 13d;
    }

    private static void ResizeSwitch(ToggleSwitch _, TemplateAppliedEventArgs e)
    {
        foreach (string name in new[] { "OuterBorder", "SwitchKnobBounds" })
            if (e.NameScope.Find<Border>(name) is { } part)
            { part.Width = 32; part.Height = 16; part.CornerRadius = new CornerRadius(8); }
        if (e.NameScope.Find<Canvas>("PART_SwitchKnob") is { } knob)
            knob.Width = knob.Height = 16;
        if (e.NameScope.Find<Grid>("PART_MovingKnobs") is { } moving)
            moving.Width = moving.Height = 16;
    }
}