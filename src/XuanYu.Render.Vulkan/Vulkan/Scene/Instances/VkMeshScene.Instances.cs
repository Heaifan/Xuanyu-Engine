using System.Numerics;
using System.Runtime.InteropServices;
using Silk.NET.Vulkan;
using XuanYu.Render;
using VkBuffer = Silk.NET.Vulkan.Buffer;

namespace XuanYu.Render.Vulkan;

internal sealed partial class VkMeshScene
{
    private VkTerrainBuffer? _instanceBuffer;
    private int _instanceCapacity;
    private Matrix4x4[] _instanceMatrices = [];
    private RenderDraw[]? _uploadedDraws;
    public Pipeline BillboardInstancePipeline => _pipeline.BillboardInstanced;
    public VkBuffer InstanceBuffer => _instanceBuffer!.Handle;
    internal long UploadInstances(RenderDraw[] draws)
    {
        if (draws.Length == 0 || ReferenceEquals(draws, _uploadedDraws)) return 0;
        if (draws.Length > _instanceCapacity)
        {
            int capacity = Math.Max(draws.Length, Math.Max(64, _instanceCapacity * 2));
            var next = new VkTerrainBuffer(_vk, _gpu, _device, (ulong)capacity * 64,
                BufferUsageFlags.VertexBufferBit);
            _instanceBuffer?.Dispose();
            _instanceBuffer = next;
            _instanceCapacity = capacity;
        }
        // 两条调用路径在上一帧 Fence 完成后才进入 Record。
        if (_instanceMatrices.Length < draws.Length) Array.Resize(ref _instanceMatrices, _instanceCapacity);
        for (int i = 0; i < draws.Length; i++) _instanceMatrices[i] = draws[i].ModelToClip;
        _instanceBuffer!.Write(MemoryMarshal.AsBytes(_instanceMatrices.AsSpan(0, draws.Length)));
        _uploadedDraws = draws;
        return (long)draws.Length * 64;
    }
}