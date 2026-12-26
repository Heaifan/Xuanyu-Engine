using System.Xml.Linq;
using Avalonia.Media;
using Avalonia.Platform;

namespace XuanYu.Editor.UI;

public static class EditorSvgGeometry
{
    private static readonly Dictionary<Uri, Geometry> Cache = [];

    public static Geometry Load(Uri resource)
    {
        if (Cache.TryGetValue(resource, out var geometry)) return geometry;
        using var stream = AssetLoader.Open(resource);
        XNamespace svg = "http://www.w3.org/2000/svg";
        var document = XDocument.Load(stream);
        var paths = document.Descendants(svg + "path").Select(path => path.Attribute("d")!.Value);
        string rule = document.Root?.Attribute("fill-rule")?.Value == "nonzero" ? "F1 " : "";
        geometry = StreamGeometry.Parse(rule + string.Join(" ", paths));
        Cache.Add(resource, geometry);
        return geometry;
    }
}
