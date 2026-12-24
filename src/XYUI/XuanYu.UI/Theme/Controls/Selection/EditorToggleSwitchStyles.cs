using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Styling;

namespace XuanYu.Editor.UI;

public static class EditorToggleSwitchStyles
{
    public static void Install(Application app)
    {
        app.Styles.Add(new Style(s => s.OfType<ToggleSwitch>())
        {
            Setters =
            {
                new Setter(ToggleSwitch.MinHeightProperty, 24d),
                new Setter(ToggleSwitch.FontFamilyProperty, EditorFontStyles.Ui),
                new Setter(ToggleSwitch.FontSizeProperty, EditorControlStyles.FontSize),
                new Setter(ToggleSwitch.PaddingProperty, new Thickness(2, 0)),
                new Setter(ToggleSwitch.VerticalContentAlignmentProperty, VerticalAlignment.Center)
            }
        });
        TemplatedControl.TemplateAppliedEvent.AddClassHandler<ToggleSwitch>(ResizeSwitch);
    }

    private static void ResizeSwitch(ToggleSwitch _, TemplateAppliedEventArgs e)
    {
        foreach (string name in new[] { "OuterBorder", "SwitchKnobBounds" })
            if (e.NameScope.Find<Border>(name) is { } part)
            {
                part.Width = 32;
                part.Height = 16;
                part.CornerRadius = EditorControlStyles.RadiusTrack;
            }
        if (e.NameScope.Find<Canvas>("PART_SwitchKnob") is { } knob)
            knob.Width = knob.Height = 16;
        if (e.NameScope.Find<Grid>("PART_MovingKnobs") is { } moving)
            moving.Width = moving.Height = 16;
    }
}
