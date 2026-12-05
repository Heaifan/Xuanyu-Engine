using System.Numerics;
using XuanYu.Editor.Preview;
using XuanYu.Runtime;
using XuanYu.World.Maps;

namespace XuanYu.Editor.Pages;

public sealed partial class Workbench
{
    public Guid? PickRuntimeEntity(int x, int y, uint width, uint height) =>
        PreviewMeshPicker.Pick(Simulation.RunningWorld!, _runtimeBridge!, x, y, width, height,
            ActiveCamera?.ViewProjection(width, height) ?? Matrix4x4.Identity);

    public Guid? PickRuntimeGeographicEntity(GeoUnifiedLodSession cpu, GeoRenderFrame frame,
        Vector2 pixel, uint width, uint height) =>
        GeoPreviewMeshPicker.Pick(Simulation.RunningWorld!, _runtimeBridge!, cpu, frame, pixel, width, height);
}