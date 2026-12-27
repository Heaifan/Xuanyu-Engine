namespace XuanYu.Editor.UI;

public enum EditorDensity
{
    Compact,
    Standard
}

public static class EditorSpacing
{
    public const double None = 0;
    public const double Micro = 2;
    public const double Xs = 4;
    public const double Sm = 6;
    public const double Md = 8;
    public const double Lg = 12;
    public const double Xl = 16;
    public const double Xxl = 20;
    public const double Xxxl = 24;
    public const double Huge = 32;
    public const double XHuge = 40;
    public const double XXHuge = 48;
    public const double XXXHuge = 64;

    public static EditorDensity Density { get; set; } = EditorDensity.Compact;
    public static double InspectorLabelWidth => Density == EditorDensity.Compact ? 64 : 80;
    public static double InspectorLabelControlGap => Md;
    public static double InspectorRowGap => Density == EditorDensity.Compact ? Xs : Md;
    public static double InspectorGroupGap => Density == EditorDensity.Compact ? Lg : Xl;
    public static double InspectorPadding => Density == EditorDensity.Compact ? Md : Lg;
}
