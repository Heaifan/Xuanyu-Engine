namespace XuanYu.World.Tests;

internal sealed class TestAssetProject : IDisposable
{
    public string Root { get; } = Path.Combine(Path.GetTempPath(), "XYE-AssetTests", Guid.NewGuid().ToString("N"));
    public TestAssetProject() => Directory.CreateDirectory(Root);
    public void Dispose()
    {
        if (Directory.Exists(Root)) Directory.Delete(Root, true);
    }
}