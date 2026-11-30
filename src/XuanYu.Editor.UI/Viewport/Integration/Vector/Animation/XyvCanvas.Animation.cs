namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas
{
    public void FitAnimationPage()
    {
        _fitPending = false;
        var area = WorkspaceBounds;
        _camera.Fit(area.X, area.Y, area.Width, area.Height);
        Publish();
    }
}