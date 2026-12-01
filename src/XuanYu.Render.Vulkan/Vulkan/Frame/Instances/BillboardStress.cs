using System.Numerics;
using Silk.NET.Vulkan;
using XuanYu.Render;

namespace XuanYu.Render.Vulkan;

internal sealed class BillboardStress
{
    private static readonly int Count = ReadCount();
    private static int ReadCount() => int.TryParse(Environment.GetEnvironmentVariable("XYE_XYA_STRESS"), out int n)
        ? Math.Clamp(n, 0, 100000) : 0;

    private RenderMesh[] _sources = [];
    private RenderDraw[] _output = [];
    private Extent2D _extent;

    internal RenderDraw[] Expand(RenderDraw[] original, Extent2D extent)
    {
        if (Count == 0 || original.Length == 0) return original;
        var sources = original.Select(d => d.Mesh).Distinct().ToArray();
        if (_extent.Width == extent.Width && _extent.Height == extent.Height &&
            _sources.SequenceEqual(sources)) return _output;
        _sources = sources; _extent = extent;
        var output = new RenderDraw[Count];
        int columns = (int)Math.Ceiling(Math.Sqrt(Count * (double)extent.Width / extent.Height));
        int rows = (Count + columns - 1) / columns;
        float sx = 1.6f / columns, sy = sx * extent.Width / extent.Height;
        for (int i = 0; i < Count; i++)
        {
            var source = sources[(int)((long)i * sources.Length / Count)];
            var transform = Matrix4x4.CreateScale(sx, sy, 1) * Matrix4x4.CreateTranslation(
                -1 + (2f * (i % columns) + 1) / columns,
                -1 + (2f * (i / columns) + 1) / rows, .01f);
            output[i] = new(source, transform, true, false) { IsBillboard = true };
        }
        return _output = output;
    }
}