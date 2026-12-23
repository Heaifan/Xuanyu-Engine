using Avalonia.Media;

namespace XuanYu.Editor.UI;

public static class EditorButtonPalette
{
    public static readonly IBrush Normal = Make("#F6F7F9");
    public static readonly IBrush Hover = Make("#E9EDF2");
    public static readonly IBrush Pressed = Make("#DCE3EB");
    public static readonly IBrush Foreground = Make("#202832");
    public static readonly IBrush Border = Make("#C9D0DA");
    public static readonly IBrush Primary = Make("#176BC4");
    public static readonly IBrush PrimaryHover = Make("#2079D3");
    public static readonly IBrush PrimaryPressed = Make("#125AA7");
    public static readonly IBrush PrimaryForeground = Make("#FFFFFF");
    public static readonly IBrush Disabled = Make("#F2F4F7");
    public static readonly IBrush DisabledForeground = Make("#A5ADB8");
    public static readonly IBrush Tool = Make("#FFFFFF");
    public static readonly IBrush Overlay = new SolidColorBrush(Color.Parse("#FFFFFF"), 0.88);
    public static readonly IBrush Selected = Make("#E5F0FD");
    public static readonly IBrush SelectedHover = Make("#D6E8FC");
    public static readonly IBrush SelectedPressed = Make("#C6DFFA");
    public static readonly IBrush SelectedForeground = Make("#176BC4");

    public static readonly IBrush Danger = Make("#FFFFFF");
    public static readonly IBrush DangerHover = Make("#FDEBED");
    public static readonly IBrush DangerPressed = Make("#F8D5D9");
    public static readonly IBrush DangerForeground = Make("#B42332");
    public static readonly IBrush DangerBorder = Make("#DDB5BA");

    internal static void Configure(bool dark)
    {
        Set(Danger, dark ? "#30363F" : "#FFFFFF");
        Set(DangerHover, dark ? "#482C32" : "#FDEBED");
        Set(DangerPressed, dark ? "#60353D" : "#F8D5D9");
        Set(DangerForeground, dark ? "#FF929A" : "#B42332");
        Set(DangerBorder, dark ? "#75444C" : "#DDB5BA");
        Set(Normal, dark ? "#30363F" : "#F6F7F9");
        Set(Hover, dark ? "#3A434F" : "#E9EDF2");
        Set(Pressed, dark ? "#465260" : "#DCE3EB");
        Set(Foreground, dark ? "#E5EAF0" : "#202832");
        Set(Border, dark ? "#49525F" : "#C9D0DA");
        Set(Primary, dark ? "#79B9FF" : "#176BC4");
        Set(PrimaryHover, dark ? "#94C8FF" : "#2079D3");
        Set(PrimaryPressed, dark ? "#60A5F0" : "#125AA7");
        Set(PrimaryForeground, dark ? "#1B1E23" : "#FFFFFF");
        Set(Disabled, dark ? "#292D33" : "#F2F4F7");
        Set(DisabledForeground, dark ? "#707985" : "#A5ADB8");
        Set(Tool, dark ? "#24282E" : "#FFFFFF");
        Set(Overlay, dark ? "#24282E" : "#FFFFFF");
        Set(Selected, dark ? "#253E59" : "#E5F0FD");
        Set(SelectedHover, dark ? "#304E6D" : "#D6E8FC");
        Set(SelectedPressed, dark ? "#395C7E" : "#C6DFFA");
        Set(SelectedForeground, dark ? "#79B9FF" : "#176BC4");
    }

    private static void Set(IBrush brush, string hex) =>
        ((SolidColorBrush)brush).Color = Color.Parse(hex);

    private static IBrush Make(string hex) => new SolidColorBrush(Color.Parse(hex));
}
