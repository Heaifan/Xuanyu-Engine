using Avalonia.Media;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal static class XylMathNodePalette
{
    private static readonly (IBrush Accent, IBrush Header, IBrush Border) Input = Create("#2868B2", "#E5EDF7", "#AABFD8", "#79B9FF", "#253E59", "#598CC1");
    private static readonly (IBrush Accent, IBrush Header, IBrush Border) Reference = Create("#258B66", "#E5F1EB", "#A9CDBE", "#72D7B2", "#24483B", "#579D80");
    private static readonly (IBrush Accent, IBrush Header, IBrush Border) Formula = Create("#8056AE", "#EDE7F6", "#BBA8D3", "#C5ADF7", "#423557", "#9C84C6");
    private static readonly (IBrush Accent, IBrush Header, IBrush Border) Output = Create("#9A7837", "#F6EDDB", "#CEBB90", "#F3D487", "#4D4027", "#C1A36C");
    internal static readonly IBrush Result = XylWorkspaceVisuals.ThemeBrush("#258B66", "#72D7B2");

    internal static (IBrush Accent, IBrush Header) For(XylMathNodeKind kind)
    { var style = Style(kind); return (style.Accent, style.Header); }
    internal static IBrush Border(XylMathNodeKind kind) => Style(kind).Border;
    private static (IBrush Accent, IBrush Header, IBrush Border) Style(XylMathNodeKind kind) => kind switch
    {
        XylMathNodeKind.Input => Input,
        XylMathNodeKind.Reference => Reference,
        XylMathNodeKind.Formula => Formula,
        _ => Output
    };
    private static (IBrush, IBrush, IBrush) Create(string accent, string header, string border,
        string darkAccent, string darkHeader, string darkBorder) =>
        (XylWorkspaceVisuals.ThemeBrush(accent, darkAccent), XylWorkspaceVisuals.ThemeBrush(header, darkHeader),
            XylWorkspaceVisuals.ThemeBrush(border, darkBorder));
}