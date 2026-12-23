using Avalonia.Media;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal static class XylMathNodePalette
{
    private static readonly (IBrush Accent, IBrush Header, IBrush Border) Input = Create("#2868B2", "#E5EDF7", "#AABFD8");
    private static readonly (IBrush Accent, IBrush Header, IBrush Border) Reference = Create("#258B66", "#E5F1EB", "#A9CDBE");
    private static readonly (IBrush Accent, IBrush Header, IBrush Border) Formula = Create("#8056AE", "#EDE7F6", "#BBA8D3");
    private static readonly (IBrush Accent, IBrush Header, IBrush Border) Output = Create("#9A7837", "#F6EDDB", "#CEBB90");
    internal static readonly IBrush Result = new SolidColorBrush(Color.Parse("#258B66"));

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
    private static (IBrush, IBrush, IBrush) Create(string accent, string header, string border) =>
        (new SolidColorBrush(Color.Parse(accent)), new SolidColorBrush(Color.Parse(header)), new SolidColorBrush(Color.Parse(border)));
}