using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

public sealed partial class ViewportSharedHost
{
    internal void DeployG07XysAtTarget(XysPackage package, string templateId)
    {
        if (!G07EntitiesReady)
            throw new InvalidOperationException("G07 数据尚未就绪，请在地形显示后部署。");
        var sample = _wb.DeployG07Xys(_g07Cpu!, _g07Source!.Camera.Target, package, templateId, out var result);
        if (result is null)
            throw new InvalidOperationException($"部署失败：{sample.Status}，请将相机目标移到有效 DEM 区域。");
    }
}