using System.Diagnostics;
using Silk.NET.Vulkan;
using XuanYu.Render;

namespace XuanYu.Render.Vulkan;

internal static unsafe partial class VkFrameCommands
{
    private static readonly bool InstanceEnabled = Environment.GetEnvironmentVariable("XYE_XYA_INSTANCING") != "0";
    private static void RecordBillboards(Vk vk, CommandBuffer cmd, VkMeshScene scene,
        IReadOnlyList<RenderDraw> draws, Extent2D extent)
    {
        long start = Stopwatch.GetTimestamp();
        var sorted = scene.PrepareBillboards(draws, extent);
        long prepared = Stopwatch.GetTimestamp();
        var batches = scene.PlanBillboards(sorted, InstanceEnabled);
        long planned = Stopwatch.GetTimestamp();
        bool hasInstances = scene.HasBillboardInstances;
        long upload = 0;
        if (hasInstances)
        {
            upload = scene.UploadInstances(sorted);
            var buffer = scene.InstanceBuffer;
            ulong offset = 0;
            vk.CmdBindVertexBuffers(cmd, 1, 1, &buffer, &offset);
        }
        long uploaded = Stopwatch.GetTimestamp();
        RenderMesh? previous = null;
        bool? active = null;
        int binds = 0, instanced = 0;
        foreach (var batch in batches)
        {
            var draw = sorted[batch.First];
            if (active != batch.Instanced)
            {
                vk.CmdBindPipeline(cmd, PipelineBindPoint.Graphics,
                    batch.Instanced ? scene.BillboardInstancePipeline : scene.BillboardPipeline);
                active = batch.Instanced;
            }
            bool bind = !ReferenceEquals(previous, draw.Mesh);
            DrawMesh(vk, cmd, scene, draw, bindMesh: bind, instances: (uint)batch.Count,
                firstInstance: batch.Instanced ? (uint)batch.First : 0);
            if (bind) binds++;
            if (batch.Instanced) instanced += batch.Count;
            previous = draw.Mesh;
        }
        long recorded = Stopwatch.GetTimestamp();
        scene.ReportBillboardDraws(sorted.Length, batches.Count, binds, instanced, upload,
            Stopwatch.GetElapsedTime(start, recorded).TotalMilliseconds,
            Stopwatch.GetElapsedTime(start, prepared).TotalMilliseconds,
            Stopwatch.GetElapsedTime(prepared, planned).TotalMilliseconds,
            Stopwatch.GetElapsedTime(planned, uploaded).TotalMilliseconds,
            Stopwatch.GetElapsedTime(uploaded, recorded).TotalMilliseconds);
    }
}