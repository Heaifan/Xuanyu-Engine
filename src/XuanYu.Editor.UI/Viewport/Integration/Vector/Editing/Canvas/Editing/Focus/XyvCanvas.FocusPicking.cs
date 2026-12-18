using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas
{
    private int PickPreviewLayer(XyvDocument? doc, XyvPoint p)
    {
        if (doc is null) return -1;
        return _focusOutside == 0 && _focusLayers.Length > 0 && doc.Visual is XyvNativeScene scene
            ? scene.PickLayer(p, _focusLayers) : doc.PickLayer(p);
    }
}