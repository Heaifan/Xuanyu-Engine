using Silk.NET.Vulkan;

namespace XuanYu.Render.Vulkan;

internal sealed unsafe class VkTrianglePipeline : IDisposable
{
    private readonly Vk _vk;
    private readonly Device _device;
    public PipelineLayout Layout { get; private set; }
    public Pipeline Handle { get; private set; }
    public Pipeline Billboard { get; private set; }
    public Pipeline BillboardInstanced { get; private set; }
    public Pipeline SurfaceOverlay { get; private set; }
    public Pipeline Mask { get; private set; }
    public Pipeline Outline { get; private set; }
    public Pipeline OverlayMask { get; private set; }
    public Pipeline OverlayOutline { get; private set; }

    public VkTrianglePipeline(Vk vk, Device device, RenderPass pass,
        Extent2D extent, DescriptorSetLayout demLayout,
        DescriptorSetLayout contourGapLayout)
    {
        _vk = vk;
        _device = device;
        var range = new PushConstantRange
        {
            StageFlags = ShaderStageFlags.VertexBit | ShaderStageFlags.FragmentBit,
            Offset = 0, Size = 128
        };
        DescriptorSetLayout* layouts = stackalloc DescriptorSetLayout[3]
            { demLayout, demLayout, contourGapLayout };
        var info = new PipelineLayoutCreateInfo
        {
            SType = StructureType.PipelineLayoutCreateInfo,
            PushConstantRangeCount = 1,
            PPushConstantRanges = &range,
            SetLayoutCount = 3, PSetLayouts = layouts
        };
        Result result = vk.CreatePipelineLayout(device, &info, null, out var layout);
        if (result != Result.Success)
            throw new InvalidOperationException($"创建 PipelineLayout 失败：{result}");
        Layout = layout;
        try
        {
            using var shaders = new VkTriangleShaders(vk, device);
            Handle = Create(shaders.Vertex, shaders.Fragment, VkSelectionPass.Base);
            Billboard = Create(shaders.Vertex, shaders.Fragment, VkSelectionPass.Billboard);
            using var instances = new VkTriangleShaders(vk, device, "billboard.vert.spv");
            BillboardInstanced = VkTrianglePipelineStates.Create(vk, device, pass, layout, extent,
                instances.Vertex, shaders.Fragment, VkSelectionPass.Billboard, instanced: true);
            SurfaceOverlay = Create(shaders.Vertex, shaders.Fragment, VkSelectionPass.SurfaceOverlay);
            Mask = Create(shaders.Vertex, shaders.Fragment, VkSelectionPass.Mask);
            Outline = Create(shaders.Vertex, shaders.Fragment, VkSelectionPass.Outline);
            OverlayMask = Create(shaders.Vertex, shaders.Fragment, VkSelectionPass.OverlayMask);
            OverlayOutline = Create(shaders.Vertex, shaders.Fragment, VkSelectionPass.OverlayOutline);
        }
        catch { Dispose(); throw; }

        Pipeline Create(ShaderModule vert, ShaderModule frag, VkSelectionPass passType) =>
            VkTrianglePipelineStates.Create(vk, device, pass, layout, extent,
                vert, frag, passType);
    }

    public void Dispose()
    {
        if (BillboardInstanced.Handle != 0) _vk.DestroyPipeline(_device, BillboardInstanced, null);
        BillboardInstanced = default;
        if (SurfaceOverlay.Handle != 0) _vk.DestroyPipeline(_device, SurfaceOverlay, null);
        SurfaceOverlay = default;
        if (Billboard.Handle != 0) _vk.DestroyPipeline(_device, Billboard, null);
        Billboard = default;
        if (OverlayOutline.Handle != 0) _vk.DestroyPipeline(_device, OverlayOutline, null);
        if (OverlayMask.Handle != 0) _vk.DestroyPipeline(_device, OverlayMask, null);
        if (Outline.Handle != 0) _vk.DestroyPipeline(_device, Outline, null);
        if (Mask.Handle != 0) _vk.DestroyPipeline(_device, Mask, null);
        if (Handle.Handle != 0) _vk.DestroyPipeline(_device, Handle, null);
        if (Layout.Handle != 0) _vk.DestroyPipelineLayout(_device, Layout, null);
        OverlayOutline = default;
        OverlayMask = default;
        Mask = default; Outline = default; Handle = default; Layout = default;
    }
}