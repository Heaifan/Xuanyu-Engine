using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

public static partial class EditorControlStyles
{
    public static void ApplyButton(Button button)
    {
        button.FontFamily = EditorFontStyles.Ui;
        button.FontSize = FontSize;
        button.Height = Height;
        button.Padding = Padding;
        button.CornerRadius = RadiusStandard;
        button.BorderThickness = BorderThicknessStandard;
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.VerticalContentAlignment = VerticalAlignment.Center;
    }
}