using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public bool SetCanvasSize(float x, float y, float width, float height)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(width) || !float.IsFinite(height) || width <= 0 || height <= 0)
            throw new InvalidDataException("画布原点必须有限，宽高必须为正数。");
        var root = new XElement(_state.Root);
        root.SetAttributeValue("viewBox", FormattableString.Invariant($"{x:R} {y:R} {width:R} {height:R}"));
        // 显式设置页面大小时同步 SVG 外在尺寸，避免导出后仍使用旧宽高。
        root.SetAttributeValue("width", FormattableString.Invariant($"{width:R}"));
        root.SetAttributeValue("height", FormattableString.Invariant($"{height:R}"));
        return Commit(root);
    }
}