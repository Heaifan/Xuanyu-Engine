using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class XylExperimentPalette
{
    internal static readonly (IBrush Accent, IBrush Header, IBrush Border) Object =
        Create("#3979BC", "#EAF2FC", "#CFDFF2");
    internal static readonly (IBrush Accent, IBrush Header, IBrush Border) Model =
        Create("#8057B5", "#F2ECFA", "#DFD3EF");
    internal static readonly (IBrush Accent, IBrush Header, IBrush Border) Experiment =
        Create("#27866B", "#E9F5EF", "#CBE5DA");
    internal static readonly IBrush Zebra = Brush("#F6F8FB");
    internal static readonly IBrush GridLine = Brush("#DCE3EA");
    internal static readonly IBrush Error = Brush("#B94A4A");
    internal static readonly IBrush Warning = Brush("#9A6B21");

    private static (IBrush, IBrush, IBrush) Create(string accent, string header, string border) =>
        (Brush(accent), Brush(header), Brush(border));
    private static IBrush Brush(string color) => new SolidColorBrush(Color.Parse(color));
}