using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SvgPath = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

internal static class EditorBrand
{
    private const string TopPathData =
        "M60 4 L116 36.5 L88.5 52.7 L60 36.5 L31.5 52.7 L4 36.5 Z";

    private const string LeftPathData =
        "M4 46 L30 61 C41 69 44 80 32 93.5 L55 107 L55 131 L4 102 C19 84 19 65 4 46 Z";

    private const string RightPathData =
        "M116 46 L90 61 C79 69 76 80 88 93.5 L65 107 L65 131 L116 102 C101 84 101 65 116 46 Z";

    private static readonly Geometry TopGeometry = Geometry.Parse(TopPathData);
    private static readonly Geometry LeftGeometry = Geometry.Parse(LeftPathData);
    private static readonly Geometry RightGeometry = Geometry.Parse(RightPathData);
    private static readonly Bitmap AppIcon = LoadAppIcon();

    public static WindowIcon CreateWindowIcon() => new(AppIcon);

    // 编辑器内部品牌标识：透明底单色母标。
    // 颜色直接跟随 EditorTheme.TextMain，因此浅色主题下为深色，深色主题下为浅色。
    public static Control CreateImage(double size)
    {
        var canvas = new Canvas
        {
            Width = 120,
            Height = 136,
            ClipToBounds = false,
            Children =
            {
                CreateMarkPath(TopGeometry),
                CreateMarkPath(LeftGeometry),
                CreateMarkPath(RightGeometry)
            }
        };

        return new Viewbox
        {
            Width = size,
            Height = size,
            Stretch = Stretch.Uniform,
            Child = canvas,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false
        };
    }

    private static SvgPath CreateMarkPath(Geometry geometry) => new()
    {
        Data = geometry,
        Fill = EditorTheme.TextMain,
        Stretch = Stretch.None,
        IsHitTestVisible = false
    };

    private static Bitmap LoadAppIcon()
    {
        using var stream = AssetLoader.Open(new Uri(
            "avares://XuanYu.Editor.UI/Assets/Brand/XYE-AppIcon.png"));
        return new Bitmap(stream);
    }
}