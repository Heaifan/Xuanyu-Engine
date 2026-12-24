using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Media;
using Avalonia.Styling;

namespace XuanYu.Editor.UI;

public static class EditorFeedbackStyles
{
    public const string ErrorClass = "xyui-error-message";
    public const string EmptyClass = "xyui-empty-state";
    public static void Install(Application app)
    {
        app.Styles.Add(new Style(s => s.OfType<ToolTip>())
        {
            Setters = { new Setter(ToolTip.BackgroundProperty, EditorTheme.PanelBg),
                new Setter(ToolTip.ForegroundProperty, EditorTheme.TextMain),
                new Setter(ToolTip.BorderBrushProperty, EditorTheme.Border),
                new Setter(ToolTip.BorderThicknessProperty, new Thickness(1)),
                new Setter(ToolTip.CornerRadiusProperty, EditorControlStyles.Radius),
                new Setter(ToolTip.PaddingProperty, new Thickness(8, 4)),
                new Setter(ToolTip.FontFamilyProperty, EditorFontStyles.Ui),
                new Setter(ToolTip.FontSizeProperty, EditorFontStyles.Caption) }
        });
        app.Styles.Add(new Style(s => s.OfType<Control>())
        {
            Setters =
            {
                new Setter(ToolTip.ShowOnDisabledProperty, true),
                new Setter(ToolTip.PlacementProperty, PlacementMode.Custom),
                new Setter(
                    ToolTip.CustomPopupPlacementCallbackProperty,
                    (CustomPopupPlacementCallback)PlaceTooltip)
            }
        });
        app.Styles.Add(new Style(s => s.OfType<TextBlock>().Class(ErrorClass))
        {
            Setters = { new Setter(TextBlock.ForegroundProperty, EditorTheme.Error),
                new Setter(TextBlock.FontFamilyProperty, EditorFontStyles.Ui),
                new Setter(TextBlock.FontSizeProperty, EditorFontStyles.Caption),
                new Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap) }
        });
        app.Styles.Add(new Style(s => s.OfType<TextBlock>().Class(EmptyClass))
        {
            Setters = { new Setter(TextBlock.ForegroundProperty, EditorTheme.TextSub),
                new Setter(TextBlock.FontFamilyProperty, EditorFontStyles.Ui),
                new Setter(TextBlock.FontSizeProperty, EditorFontStyles.Secondary),
                new Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap),
                new Setter(TextBlock.MarginProperty, new Thickness(12)) }
        });
        app.Styles.Add(new Style(s => s.OfType<Window>())
        {
            Setters = { new Setter(Window.BackgroundProperty, EditorTheme.PanelBg),
                new Setter(Window.ForegroundProperty, EditorTheme.TextMain),
                new Setter(Window.FontSizeProperty, EditorControlStyles.FontSize) }
        });
    }

    private static void PlaceTooltip(CustomPopupPlacement placement)
    {
        placement.Anchor = PopupAnchor.Bottom;
        placement.Gravity = PopupGravity.Bottom;
        placement.ConstraintAdjustment = PopupPositionerConstraintAdjustment.FlipY |
            PopupPositionerConstraintAdjustment.SlideX |
            PopupPositionerConstraintAdjustment.SlideY;
        placement.Offset = new Point(0, 8);
    }
}