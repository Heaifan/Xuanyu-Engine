using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class EditorAxisPalette
{
    public static readonly IBrush X = new SolidColorBrush(Color.Parse("#DF4141"));
    public static readonly IBrush Y = new SolidColorBrush(Color.Parse("#31AD58"));
    public static readonly IBrush Z = new SolidColorBrush(Color.Parse("#307CE9"));

    public static IBrush Label(string axis) => axis switch
    {
        "X" => X, "Y" => Y, "Z" => Z, _ => EditorTheme.TextSub
    };
}