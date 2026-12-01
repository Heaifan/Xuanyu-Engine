using Avalonia;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas
{
    public bool TryAssetDrop(Point position,out XyvPoint point)
    {
        point=DocumentAt(position);
        return Plot.Contains(position);
    }
}