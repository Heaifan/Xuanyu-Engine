using XuanYu.Editor.Pages;
using XuanYu.Editor.Preview;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

public sealed partial class ViewportSharedHost
{
    private readonly EntityAnnotationOverlay _entityAnnotations = new() { IsVisible = false };
    private IReadOnlyList<EntityOverlayNode> _entityAnnotationFrame = [];

    private void CaptureEntityAnnotations(uint width, uint height, GeoRenderFrame? geographic = null)
    {
        var scene = _wb.Scene;
        _entityAnnotationFrame = _wb.CurrentId == PageId.World && !_wb.IsSimulating &&
            (scene.ShowEntityNames || scene.ShowOrganizationLinks)
            ? scene.CaptureEntityOverlay(geographic is null ? scene.ViewProjection(width, height) : default,
                width, height, geographic) : [];
    }

    private void DisplayEntityAnnotations(uint width, uint height)
    {
        var scene = _wb.Scene;
        bool visible = _wb.CurrentId == PageId.World && !_wb.IsSimulating;
        _entityAnnotations.SetFrame(_entityAnnotationFrame, width, height,
            visible && scene.ShowEntityNames, visible && scene.ShowOrganizationLinks);
    }
}