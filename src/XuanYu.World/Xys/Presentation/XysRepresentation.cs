using System.Text.Json;

namespace XuanYu.World.Xys;

public sealed record XysRepresentation(Guid Asset, string SizeMode, double Size)
{
    internal static XysRepresentation? Read(JsonElement template)
    {
        if (!template.TryGetProperty("representation", out var node)) return null;
        XysJson.Shape(node, "asset sizeMode size", "asset sizeMode size");
        Guid asset = node.GetProperty("asset").GetGuid();
        string mode = XysJson.Text(node.GetProperty("sizeMode"));
        double size = node.GetProperty("size").GetDouble();
        if (asset == Guid.Empty || mode is not ("pixels" or "meters") || !double.IsFinite(size) || size <= 0)
            throw new InvalidDataException("无效的表现资源、尺寸模式或尺寸。");
        return new(asset, mode, size);
    }
}