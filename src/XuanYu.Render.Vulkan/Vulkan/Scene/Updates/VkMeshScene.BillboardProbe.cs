namespace XuanYu.Render.Vulkan;

internal sealed partial class VkMeshScene
{
    private static readonly bool BillboardProbe = Environment.GetEnvironmentVariable("XYE_XYA_GPU") == "1";
    private int _billboardProbeFrames;
    internal void ReportBillboardDraws(int objects, int draws, int binds, int instanced, long upload, double milliseconds,
        double prepare, double plan, double transfer, double record)
    {
        if (!BillboardProbe || objects == 0) return;
        if (++_billboardProbeFrames != 1 && _billboardProbeFrames % 120 != 0) return;
        Console.WriteLine($"[XYA/GPU] 对象={objects} Draw={draws} 网格绑定={binds} 实例化对象={instanced} " +
            $"实例上传={upload} 字节 兵牌命令={milliseconds:F3}ms 累计缓冲新建={VertexBufferCreateCount} " +
            $"累计顶点上传={VertexBufferUploadBytes} 字节 准备={prepare:F3}ms 批次={plan:F3}ms " +
            $"矩阵写入={transfer:F3}ms 录制={record:F3}ms " +
            $"二维新建={_billboardCreates} 二维复用={_billboardReuses} 二维顶点写入={_billboardWritten} 字节");
    }
}