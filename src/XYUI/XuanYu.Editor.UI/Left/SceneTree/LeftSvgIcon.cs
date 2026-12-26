using XuanYu.Editor.Xya;
using Avalonia;
using Avalonia.Layout;
using Avalonia.Media;
using SvgPath = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI.Left;

internal static class LeftSvgIcon
{
    private const string Root = "avares://XuanYu.Editor.UI/Assets/Left/";
    private static readonly IBrush Standard = new SolidColorBrush(Color.Parse("#58738D"));
    private static readonly IBrush Folder = new SolidColorBrush(Color.Parse("#BA8738"));
    public static SvgPath Create(string key, int size = 16)
    {
        bool chevron = key.StartsWith("Controls/chevron-", StringComparison.Ordinal);
        double scale = chevron ? 0.74 : 0.86;
        var icon = new SvgPath
        {
            Data = GeometryFor(key), Width = size, Height = size, Stretch = Stretch.Uniform,
            Stroke = key.Contains("folder", StringComparison.Ordinal) ? Folder : Standard,
            StrokeThickness = 1.7, StrokeLineCap = PenLineCap.Round, Fill = Brushes.Transparent,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            // 保持布局占位，缩小图形本身，避免 Left 树节点的缩进发生变化。
            RenderTransform = new ScaleTransform(scale, scale), RenderTransformOrigin = RelativePoint.Center,
            IsHitTestVisible = false
        };
        if (key == "Terrain/terrain-data") { icon.Fill = Standard; icon.Stroke = null; }
        if (key == "Terrain/heightfield") icon.Fill = Standard;
        return icon;
    }
    internal static SvgPath CreateBoundFolder(FolderSystem? system, int size = 16)
    {
        var icon = Create("Nodes/folder", size);
        icon.Fill = icon.Stroke = ToolBrandIcon.FolderColor(system);
        return icon;
    }

    internal static SvgPath CreateFile(ProjectFileNode node, int size = 16)
    {
        var (key, color) = node.Kind == ProjectResourceKind.XysAsset ? node.AssetKind switch
        {
            ProjectAssetKind.XysProperty => ("Types/tag", "#6479BA"),
            ProjectAssetKind.XysComponent => ("Types/blocks", "#C58A32"),
            ProjectAssetKind.XysTemplate => ("Types/box", "#0D9488"),
            _ => (ForFileName(node.Name), "")
        } : (ForFileName(node.Name), "");
        var icon = Create(key, size);
        if (color.Length != 0) icon.Stroke = new SolidColorBrush(Color.Parse(color));
        return icon;
    }

    public static string ForFileName(string name) =>
        ProjectFileFormats.CanonicalExtension(name) switch
        {
            ".cs" or ".csproj" or ".axaml" or ".xml" => "Types/code",
            ".xyobj" => "Types/xyl-object",
            ".xymdl" or ".xycmp" => "Types/xyl-model",
            ".xyrwf" => "Types/xyr-workflow",
            ".xyexp" => "Types/xyl-experiment",
            ".dem" or ".tif" => "Terrain/terrain-data",
            ".json" or ".yaml" or ".yml" => "Types/data",
            ".xyscn" => "Nodes/scene",
            ".xyprj" => "Nodes/project",
            ".png" or ".jpg" or ".jpeg" or ".webp" or ".svg" => "Types/image",
            ".glb" or ".gltf" or ".obj" or ".fbx" or ".stl" => "Types/model",
            _ => "Nodes/file"
        };
    private static Geometry GeometryFor(string key) => EditorSvgGeometry.Load(new Uri(Root + key + ".svg"));
}
