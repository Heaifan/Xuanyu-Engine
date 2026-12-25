using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace XuanYu.Editor.UI.Right;

internal sealed partial class RightNumberField
{
    private (Border Surface, TextBlock Display, TextBox Edit) BuildLayout(string axis, float initial, bool wide, string unit, bool compact)
    {
        Height = compact ? 48 : EditorControlStyles.Height;
        Margin = compact ? new Thickness(0) : new Thickness(8, 0);
        if (compact)
        {
            RowDefinitions = new RowDefinitions("14,*");
            ColumnDefinitions = new ColumnDefinitions("*");
        }
        else
        {
            ColumnDefinitions = new ColumnDefinitions
            {
                new ColumnDefinition(new GridLength(wide ? EditorSpacing.InspectorLabelWidth : 22)),
                new ColumnDefinition(new GridLength(1, GridUnitType.Star))
            };
            ColumnSpacing = EditorSpacing.InspectorLabelControlGap;
        }
        var label = new TextBlock
        {
            Text = axis, FontSize = EditorFontStyles.Caption, FontFamily = EditorFontStyles.Ui,
            Foreground = EditorAxisPalette.Label(axis),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = wide || compact ? HorizontalAlignment.Left : HorizontalAlignment.Center
        };
        var display = new TextBlock
        {
            Text = TransformNumber.Display(initial), FontSize = EditorControlStyles.FontSize,
            FontFamily = EditorFontStyles.Ui,
            Foreground = EditorTheme.TextMain,
            TextAlignment = compact ? TextAlignment.Left : TextAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = compact ? new Thickness(1, 0, 1, 0) : EditorControlStyles.Padding
        };
        var edit = new TextBox
        {
            Text = TransformNumber.Edit(initial),
            FontFamily = EditorFontStyles.Ui,
            FontSize = EditorControlStyles.FontSize, MinHeight = 0, MinWidth = 0,
            Padding = compact ? new Thickness(1, 0, 1, 0) : EditorControlStyles.Padding,
            Background = Brushes.Transparent, Foreground = EditorTheme.TextMain,
            BorderThickness = new Thickness(0),
            TextAlignment = compact ? TextAlignment.Left : TextAlignment.Right,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        var surface = new Border
        {
            Height = EditorControlStyles.Height - 2,
            Background = compact ? EditorTheme.InputBg : Brushes.Transparent,
            BorderBrush = compact ? EditorTheme.Border : Brushes.Transparent,
            BorderThickness = compact ? new Thickness(1) : new Thickness(0),
            CornerRadius = compact ? EditorControlStyles.Radius : new CornerRadius(0),
            ClipToBounds = true, Child = SurfaceContent(display)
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
        ToolTip.SetTip(surface, "单击编辑；水平拖动调整数值；Shift 精调，Ctrl 快调");
        var stepper = compact ? (Control)surface : CreateStepper(surface, unit);
        if (compact)
        {
            Grid.SetRow(surface, 1);
            Children.Add(label);
            Children.Add(surface);
        }
        else
        {
            Grid.SetColumn(stepper, 1);
            Children.Add(label);
            Children.Add(stepper);
        }
        return (surface, display, edit);
    }
    private Control SurfaceContent(Control content)
    {
        if (!_compact) return content;
        var contentGrid = _compactContent ??= new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("3,*")
        };
        contentGrid.Children.Clear();
        contentGrid.Children.Add(new Border { Background = EditorAxisPalette.Label(_axis) });
        Grid.SetColumn(content, 1);
        contentGrid.Children.Add(content);
        return contentGrid;
    }
}