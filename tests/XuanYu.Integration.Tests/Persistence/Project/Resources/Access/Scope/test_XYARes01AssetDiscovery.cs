using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYARes01AssetDiscovery
{
    [Fact]
    public void DiscoversAssetsWithoutRegisteringAndResolvesAfterRename()
    {
        using var temp = new TestAssetProject();
        var context = new ProjectContext();
        context.Create(temp.Root, "测试");
        var resources = context.Resources!;
        string folder = resources.CreateDirectory(temp.Root, "业务");
        string raw = Path.Combine(folder, "raw.json");
        File.WriteAllText(raw, "{\"format\":\"XYS\"}");
        string ordinary = Path.Combine(folder, "ordinary.json");
        File.WriteAllText(ordinary, "{}");
        var assets = resources.DiscoverAssets();
        var package = Assert.Single(assets, a => a.SourcePath == raw);
        Assert.Equal(ProjectAssetKind.XysPackage, package.Kind);
        Assert.Null(package.Id);
        Assert.False(File.Exists(raw + ".asset-id"));
        Assert.Equal(ProjectAssetKind.Json, Assert.Single(assets, a => a.SourcePath == ordinary).Kind);
        Assert.DoesNotContain(assets, a => a.Name == "project.xyprj" || a.Name.EndsWith(".asset-id"));
        Guid id = resources.Register(ordinary);
        string renamed = Path.Combine(folder, "renamed.json");
        File.Move(ordinary, renamed);
        File.Move(ordinary + ".asset-id", renamed + ".asset-id");
        var resolved = resources.ResolveAsset(id);
        Assert.NotNull(resolved);
        Assert.Equal(renamed, resolved.SourcePath);
        Assert.Equal(id.ToString("D"), resolved.Id);
        Assert.Null(resources.ResolveAsset(Guid.NewGuid()));
    }

    [Fact]
    public void DuplicateIdentityIsNotResolvedArbitrarily()
    {
        using var temp = new TestAssetProject();
        var context = new ProjectContext();
        context.Create(temp.Root, "测试");
        var resources = context.Resources!;
        string a = Path.Combine(temp.Root, "a.json"), b = Path.Combine(temp.Root, "b.json");
        File.WriteAllText(a, "{}");
        File.WriteAllText(b, "{}");
        Guid id = resources.Register(a);
        File.Copy(a + ".asset-id", b + ".asset-id");
        Assert.Throws<InvalidDataException>(() => resources.ResolveAsset(id));
    }
}