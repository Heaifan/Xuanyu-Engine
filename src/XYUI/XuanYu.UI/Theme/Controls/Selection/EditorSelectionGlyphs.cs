using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Styling;
using Path = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

public static class EditorSelectionGlyphs
{
    private const string Down = "M0 2 L0.8 1.2 L4 4.4 L7.2 1.2 L8 2 L4 6 Z";
    private const string Right = "M2 0 L1.2 0.8 L4.4 4 L1.2 7.2 L2 8 L6 4 Z";
    private const double DropDownSize = 12;

    public const string ArrowUp = "M3 8 L8 3 L13 8 M8 3 V14";
    public const string ArrowDown = "M3 8 L8 13 L13 8 M8 2 V13";

    public static PathIcon CreateChevronIcon(bool expanded) => new()
    {
        Data = EditorSvgGeometry.Parse(expanded ? Down : Right), Width = 12, Height = 12,
        Foreground = EditorTheme.TextSub, IsHitTestVisible = false
    };

    public static PathIcon CreateDropDownIcon() => new()
    {
        Data = EditorSvgGeometry.Parse(Down), Width = DropDownSize, Height = DropDownSize,
        Foreground = EditorTheme.TextSub, IsHitTestVisible = false
    };

    public static void Install(Application app)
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
            Setters = { new Setter(PathIcon.DataProperty, EditorSvgGeometry.Parse(Down)),
                new Setter(PathIcon.WidthProperty, DropDownSize), new Setter(PathIcon.HeightProperty, DropDownSize) }
        });
        // Fluent 的树箭头使用填充路径；保留原有 ToggleButton 与展开绑定。
        app.Styles.Add(new Style(s => s.OfType<ToggleButton>().Name("PART_ExpandCollapseChevron")
            .Template().OfType<Path>().Name("ChevronPath"))
        {
            Setters = { new Setter(Path.DataProperty, EditorSvgGeometry.Parse(Right)),
                new Setter(Path.WidthProperty, 8d), new Setter(Path.HeightProperty, 8d) }
        });
        app.Styles.Add(new Style(s => s.OfType<ToggleButton>().Name("PART_ExpandCollapseChevron")
            .Class(":checked").Template().OfType<Path>().Name("ChevronPath"))
        {
            Setters = { new Setter(Path.DataProperty, EditorSvgGeometry.Parse(Down)) }
        });
        EditorRadioButtonStyles.Install(app);
        EditorToggleSwitchStyles.Install(app);
        TemplatedControl.TemplateAppliedEvent.AddClassHandler<RadioButton>(ResizeRadio);
    }

    private static void ResizeRadio(RadioButton _, TemplateAppliedEventArgs e)
    {
        foreach (string name in new[] { "OuterEllipse", "CheckOuterEllipse", "CheckGlyph" })
            if (e.NameScope.Find<Ellipse>(name) is { } part)
                part.Width = part.Height = name == "CheckGlyph" ? 5d : 13d;
    }

}