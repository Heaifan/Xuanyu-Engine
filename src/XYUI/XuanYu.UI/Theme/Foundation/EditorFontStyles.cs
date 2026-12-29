using Avalonia.Media;

namespace XuanYu.Editor.UI;

public static class EditorFontStyles
{
    public static readonly FontFamily Ui = new("Microsoft YaHei UI, Microsoft YaHei, Noto Sans CJK SC");
    public static readonly FontFamily Code = new("Cascadia Mono, Consolas, DejaVu Sans Mono, Microsoft YaHei");
    public static readonly FontFamily Math = new("KaiTi, Kaiti SC, Noto Serif CJK SC, DejaVu Serif");

    public const double Hero = 19;
    public const double Title = 14;
    public const double Body = 13;
    public const double Secondary = 12;
    public const double Caption = 11;
    public const double Badge = 10;
    public const double Tool = 8.5;
    public const double CodeBody = 12;
    public const double CodeLineNumber = 11;
}
