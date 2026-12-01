using XuanYu.Render;

namespace XuanYu.Render.Vulkan;

internal sealed unsafe partial class VkMeshBuffer
{
    // SyncMeshes 只在上一帧 Fence 完成后更新；顶点容量和索引布局已由复用策略保证。
    public long UpdateBillboard(RenderMesh previous, RenderMesh next)
    {
        if (previous.Vertices.Span.SequenceEqual(next.Vertices.Span)) return 0;
        ulong bytes = (ulong)next.VertexCount * VertexFloatCount * sizeof(float);
        void* mapped = null;
        Check(_vk.MapMemory(_device, _memory, 0, bytes, 0, &mapped), "映射二维姿态缓冲区");
        try { CopyVertices(mapped, next, default); }
        finally { _vk.UnmapMemory(_device, _memory); }
        return (long)bytes;
    }
}