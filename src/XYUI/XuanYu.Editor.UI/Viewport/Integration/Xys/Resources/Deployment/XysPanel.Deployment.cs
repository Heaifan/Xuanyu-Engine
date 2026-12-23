using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    internal XysPackage GetDeploymentPackage()
    {
        RequireValidSource();
        return _document.Package;
    }
}