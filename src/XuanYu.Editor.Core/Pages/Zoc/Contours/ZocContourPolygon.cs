using XuanYu.World.Zoc;

namespace XuanYu.Editor.Pages;

internal static class ZocContourPolygon
{
    // 每个三角形使用相同的线性权重划分四种标签；共享边上的交点一致。
    public static List<ZocContourVertex> Clip(ZocContourVertex a,
        ZocContourVertex b, ZocContourVertex c, int label)
    {
        List<ZocContourVertex> polygon = [a, b, c];
        for (int other = 0; other < 4 && polygon.Count != 0; other++)
        {
            if (other == label) continue;
            var next = new List<ZocContourVertex>(polygon.Count + 1);
            var previous = polygon[^1];
            float p = previous.Score(label) - previous.Score(other);
            foreach (var current in polygon)
            {
                float q = current.Score(label) - current.Score(other);
                if ((p >= 0) != (q >= 0))
                    next.Add(previous.Mix(current, (double)p / (p - q)));
                if (q >= 0) next.Add(current);
                previous = current;
                p = q;
            }
            polygon = next;
        }
        return polygon;
    }

    public static ZocLabel Neighbor(ZocContourVertex a, ZocContourVertex b, int label)
    {
        for (int other = 0; other < 4; other++)
            if (other != label && MathF.Abs(a.Score(label) - a.Score(other)) < 0.00001f &&
                MathF.Abs(b.Score(label) - b.Score(other)) < 0.00001f)
                return (ZocLabel)other;
        return (ZocLabel)label;
    }
}