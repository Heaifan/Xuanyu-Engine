using Avalonia.Media;

namespace XuanYu.Editor.UI;

public static class EditorTheme
{
    public static readonly IBrush WindowBg = Make("#F2F4F7");
    public static readonly IBrush PanelBg = Make("#FFFFFF");
    public static readonly IBrush PanelHeaderBg = Make("#F2F4F7");
    public static readonly IBrush ViewportBg = Make("#FAFCFE");
    public static readonly IBrush Border = Make("#C9D0DA");
    public static readonly IBrush Accent = Make("#176BC4");
    public static readonly IBrush AccentSoft = Make("#E5F0FD");
    public static readonly IBrush Selection = Make("#B7D7FF");
    public static readonly IBrush TabIdle = Make("#F6F7F9");
    public static readonly IBrush TextMain = Make("#202832");
    public static readonly IBrush TextSub = Make("#657180");
    public static readonly IBrush TextMuted = Make("#657180");
    public static readonly IBrush InputBg = Make("#FFFFFF");
    public static readonly IBrush Hover = Make("#E9EDF2");
    public static readonly IBrush Pressed = Make("#DCE3EB");
    public static readonly IBrush Error = Make("#B42332");

    public static void Configure(bool dark)
    {
        EditorButtonPalette.Configure(dark);
        Set(WindowBg, dark ? "#1B1E23" : "#F2F4F7");
        Set(PanelBg, dark ? "#24282E" : "#FFFFFF");
        Set(PanelHeaderBg, dark ? "#24282E" : "#F2F4F7");
        Set(ViewportBg, dark ? "#1B1E23" : "#FAFCFE");
        Set(Border, dark ? "#49525F" : "#C9D0DA");
        Set(Accent, dark ? "#79B9FF" : "#176BC4");
        Set(AccentSoft, dark ? "#253E59" : "#E5F0FD");
        Set(Selection, dark ? "#345D86" : "#B7D7FF");
        Set(TabIdle, dark ? "#30363F" : "#F6F7F9");
        Set(TextMain, dark ? "#E5EAF0" : "#202832");
        Set(TextSub, dark ? "#A6B0BD" : "#657180");
        Set(TextMuted, dark ? "#A6B0BD" : "#657180");
        Set(InputBg, dark ? "#1E2228" : "#FFFFFF");
        Set(Hover, dark ? "#3A434F" : "#E9EDF2");
        Set(Pressed, dark ? "#465260" : "#DCE3EB");
        Set(Error, dark ? "#FF929A" : "#B42332");
    }

    private static void Set(IBrush brush, string hex) =>
        ((SolidColorBrush)brush).Color = Color.Parse(hex);

    private static IBrush Make(string hex) => new SolidColorBrush(Color.Parse(hex));
}