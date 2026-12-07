using Avalonia.Media;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal static class XylMathNodePalette
{
    private static readonly (IBrush Accent, IBrush Header) Input = Create("#4A90D9", "#264A90D9");
    private static readonly (IBrush Accent, IBrush Header) Reference = Create("#3A9D8F", "#263A9D8F");
    private static readonly (IBrush Accent, IBrush Header) Formula = Create("#6F7EDB", "#266F7EDB");
    private static readonly (IBrush Accent, IBrush Header) Output = Create("#D79A3F", "#26D79A3F");

    internal static (IBrush Accent, IBrush Header) For(XylMathNodeKind kind) => kind switch
    {
        XylMathNodeKind.Input => Input,
        XylMathNodeKind.Reference => Reference,
        XylMathNodeKind.Formula => Formula,
        _ => Output
    };

    private static (IBrush, IBrush) Create(string accent, string header) =>
        (new SolidColorBrush(Color.Parse(accent)), new SolidColorBrush(Color.Parse(header)));
}