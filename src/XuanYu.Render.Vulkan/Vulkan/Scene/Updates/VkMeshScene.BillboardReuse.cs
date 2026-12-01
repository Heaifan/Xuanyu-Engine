using XuanYu.Render;

namespace XuanYu.Render.Vulkan;

internal sealed partial class VkMeshScene
{
    private long _billboardCreates, _billboardReuses, _billboardWritten;

    private void TryReuseBillboardBuffer(RenderDraw draw, HashSet<RenderMesh> active)
    {
        var previous = BillboardMeshReuse.Find(draw, active,
            _buffers.Where(x => x.Value.HasNoDemUv).Select(x => x.Key));
        if (previous is null) return;
        var buffer = _buffers[previous];
        long bytes = buffer.UpdateBillboard(previous, draw.Mesh);
        _buffers.Remove(previous);
        _buffers.Add(draw.Mesh, buffer);
        VertexBufferUploadBytes += bytes;
        _billboardReuses++;
        _billboardWritten += bytes;
    }

    private void ReportBillboardCreate(RenderMesh mesh)
    {
        _billboardCreates++;
        _billboardWritten += FullBytes(mesh);
        if (_billboardCreates == 1 || BillboardProbe && _billboardCreates % 120 == 0)
            Console.WriteLine($"[C03/GPU] 二维缓冲区新建：{mesh.AssetId}，{mesh.VertexCount} 顶点，累计={_billboardCreates}");
    }
}