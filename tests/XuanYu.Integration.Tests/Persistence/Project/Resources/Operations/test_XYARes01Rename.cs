using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYARes01Rename
{
    [Theory]
    [InlineData("item.json", "item.txt")]
    [InlineData("item.svg", "item.json")]
    [InlineData("item.txt", "item")]
    public void RejectExtensionChange(string original, string target)
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string path = resources.CreateFile(temp.Root, original);
        var id = resources.ReadIdentity(path); var content = File.ReadAllBytes(path);
        Assert.Throws<ArgumentException>(() => resources.Rename(path, target));
        Assert.Equal(id, resources.ReadIdentity(path));
        Assert.Equal(content, File.ReadAllBytes(path));
        Assert.False(File.Exists(Path.Combine(temp.Root, target)));
    }

    [Fact]
    public void RenameWithDotsKeepsIdentityAndRefreshesCatalog()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string path = resources.CreateFile(temp.Root, "item.json");
        var id = resources.ReadIdentity(path); var content = File.ReadAllBytes(path);
        string next = resources.Rename(path, "item.V2.json");
        Assert.Equal(Path.Combine(temp.Root, "item.V2.json"), next);
        Assert.Equal(id, resources.ReadIdentity(next));
        Assert.Equal(content, File.ReadAllBytes(next));
        Assert.False(File.Exists(path)); Assert.False(File.Exists(path + ".asset-id"));
        Assert.Contains(resources.RefreshCatalog().Descendants(), n => n.Path == next);
    }

    [Fact]
    public void DirectoryNameMayContainDots()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string path = resources.CreateDirectory(temp.Root, "Supply.V1");
        string next = resources.Rename(path, "Supply.V2");
        Assert.True(Directory.Exists(next)); Assert.False(Directory.Exists(path));
    }

    [Fact]
    public void ExtensionlessFileCannotGainExtension()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string path = Path.Combine(temp.Root, "README"); File.WriteAllText(path, "test");
        Assert.Throws<ArgumentException>(() => resources.Rename(path, "README.txt"));
        Assert.Equal("test", File.ReadAllText(path));
    }
}