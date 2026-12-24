using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class XylExperimentPalette
{
    internal static readonly (IBrush Accent, IBrush Header, IBrush Border) Object =
        Create("#3979BC");
    internal static readonly (IBrush Accent, IBrush Header, IBrush Border) Model =
        Create("#8057B5");
    internal static readonly (IBrush Accent, IBrush Header, IBrush Border) Experiment =
        Create("#27866B");
    internal static readonly IBrush Zebra = EditorTheme.TabIdle;
    internal static readonly IBrush GridLine = EditorTheme.Border;
    internal static readonly IBrush Error = Brush("#B94A4A");
    internal static readonly IBrush Warning = Brush("#9A6B21");

    private static (IBrush Accent, IBrush Header, IBrush Border) Create(string accent) =>
        (Brush(accent), EditorTheme.PanelHeaderBg, EditorTheme.Border);

    private static IBrush Brush(string color) => new SolidColorBrush(Color.Parse(color));
}
