namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas
{
    public void FitAnimationPage()
    {
        _fitPending = false;
        _camera.Fit(_box.X, _box.Y, _box.Width, _box.Height);
        Publish();
    }
}