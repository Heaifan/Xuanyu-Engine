using Silk.NET.Vulkan;
using XuanYu.Render;

namespace XuanYu.Render.Vulkan;

internal sealed partial class VkMeshScene
{
    private readonly BillboardStress _stress = new();
    private readonly BillboardFramePlan _billboardPlan = new();
    internal RenderDraw[] PrepareBillboards(IReadOnlyList<RenderDraw> draws, Extent2D extent) =>
        _stress.Expand(BillboardBatchPlanner.Sort(draws), extent);
    internal IReadOnlyList<BillboardBatch> PlanBillboards(RenderDraw[] draws, bool enabled) =>
        _billboardPlan.Get(draws, enabled);
    internal bool HasBillboardInstances => _billboardPlan.HasInstances;
}