using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    internal XysPackage GetDeploymentPackage() => _entityWorkspace?.GetDeploymentPackage() ??
        throw new InvalidOperationException("请先在世界页 XYS 打开或创建实体资源包。");
}