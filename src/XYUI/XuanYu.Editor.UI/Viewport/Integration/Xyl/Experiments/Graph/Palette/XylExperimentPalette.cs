using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class XylExperimentPalette
{
    internal static readonly (IBrush Accent, IBrush Header, IBrush Border) Object =
        Create("#3979BC", "#79B9FF");
    internal static readonly (IBrush Accent, IBrush Header, IBrush Border) Model =
        Create("#8057B5", "#C5ADF7");
    internal static readonly (IBrush Accent, IBrush Header, IBrush Border) Experiment =
        Create("#27866B", "#72D7B2");
    internal static readonly IBrush Zebra = EditorTheme.TabIdle;
    internal static readonly IBrush GridLine = EditorTheme.Border;
    internal static readonly IBrush Error = XylWorkspaceVisuals.ThemeBrush("#B94A4A", "#FF929A");
    internal static readonly IBrush Warning = XylWorkspaceVisuals.ThemeBrush("#9A6B21", "#F3D487");

    private static (IBrush Accent, IBrush Header, IBrush Border) Create(string light, string dark) =>
        (XylWorkspaceVisuals.ThemeBrush(light, dark), EditorTheme.PanelHeaderBg, EditorTheme.Border);
}
