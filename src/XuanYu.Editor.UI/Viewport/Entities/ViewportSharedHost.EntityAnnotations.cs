using System.Numerics;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Preview;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

public sealed partial class ViewportSharedHost
{
    private readonly EntityAnnotationOverlay _entityAnnotations = new() { IsVisible = false };
    private IReadOnlyList<EntityOverlayNode> _entityAnnotationFrame = [];

    private bool EntityAnnotationsVisible => _wb.CurrentId == PageId.World ||
        (_wb.CurrentId == PageId.Simulation && _wb.IsSimulating);

    private void CaptureEntityAnnotations(uint width, uint height, GeoRenderFrame? geographic = null)
    {
        var scene = _wb.Scene;
        if (!EntityAnnotationsVisible || (!scene.ShowEntityNames && !scene.ShowOrganizationLinks))
        { _entityAnnotationFrame = []; return; }
        var projection = geographic is not null ? default : _wb.IsSimulating
            ? _wb.ActiveCamera?.ViewProjection(width, height) ?? Matrix4x4.Identity
            : scene.ViewProjection(width, height);
        _entityAnnotationFrame = _wb.CaptureViewportEntityOverlay(projection, width, height, geographic);
    }

    private void DisplayEntityAnnotations(uint width, uint height)
    {
        var scene = _wb.Scene;
        _entityAnnotations.SetFrame(_entityAnnotationFrame, width, height,
            EntityAnnotationsVisible && scene.ShowEntityNames, EntityAnnotationsVisible && scene.ShowOrganizationLinks);
    }
}