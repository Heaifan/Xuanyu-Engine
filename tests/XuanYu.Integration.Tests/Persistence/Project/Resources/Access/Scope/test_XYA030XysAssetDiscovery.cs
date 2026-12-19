using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA030XysAssetDiscovery
{
    [Theory]
    [InlineData("valueType", "type.faction", ProjectAssetKind.XysValueType)]
    [InlineData("property", "property.health", ProjectAssetKind.XysProperty)]
    [InlineData("component", "cmp.health", ProjectAssetKind.XysComponent)]
    [InlineData("template", "tpl.player", ProjectAssetKind.XysTemplate)]
    public void DiscoversAndResolvesIndependentAsset(string kind, string id, ProjectAssetKind expected)
    {
        using var temp = new TestAssetProject();
        var context = new ProjectContext();
        context.Create(temp.Root, "测试");
        var resources = context.Resources!;
        string folder = resources.CreateDirectory(temp.Root, "业务");
        string path = WriteAsset(folder, kind, id);
        var asset = Assert.Single(resources.DiscoverAssets(), a => a.SourcePath == path);
        Assert.Equal(expected, asset.Kind);
        Assert.Null(asset.Id);
        Assert.False(File.Exists(path + ".asset-id"));
        Guid guid = resources.Register(path);
        var resolved = resources.ResolveAsset(guid);
        Assert.NotNull(resolved);
        Assert.Equal(path, resolved.SourcePath);
        Assert.Equal(expected, resolved.Kind);
        Assert.Equal(guid.ToString("D"), resolved.Id);
        Assert.Single(resources.QueryAssets(expected, ProjectAssetSystem.Xys, folder));
    }

    [Fact]
    public void QueriesIndependentAssetsAcrossBusinessDirectories()
    {
        using var temp = new TestAssetProject();
        var context = new ProjectContext();
        context.Create(temp.Root, "测试");
        var resources = context.Resources!;
        string player = resources.CreateDirectory(temp.Root, "Player");
        string enemy = resources.CreateDirectory(temp.Root, "PlayerEnemy");
        string nested = resources.CreateDirectory(player, "Nested");
        string a = WriteAsset(player, "property", "property.health");
        string b = WriteAsset(enemy, "property", "property.armor");
        string c = WriteAsset(nested, "component", "cmp.health");
        var scoped = resources.QueryAssets(system: ProjectAssetSystem.Xys, directory: player);
        Assert.Equal(2, scoped.Count);
        Assert.Contains(scoped, asset => asset.SourcePath == a);
        Assert.Contains(scoped, asset => asset.SourcePath == c);
        Assert.DoesNotContain(scoped, asset => asset.SourcePath == b);
        var all = resources.QueryAssets(ProjectAssetKind.XysProperty, ProjectAssetSystem.Xys);
        Assert.Contains(all, asset => asset.SourcePath == a);
        Assert.Contains(all, asset => asset.SourcePath == b);
        Assert.Single(resources.QueryAssets(ProjectAssetKind.XysProperty, ProjectAssetSystem.Xys, player));
        Assert.Empty(resources.QueryAssets(system: ProjectAssetSystem.Xyl, directory: player));
    }

    [Fact]
    public void PreservesLegacyAndOrdinaryJsonClassification()
    {
        using var temp = new TestAssetProject();
        var context = new ProjectContext();
        context.Create(temp.Root, "测试");
        var resources = context.Resources!;
        string folder = resources.CreateDirectory(temp.Root, "业务");
        string legacy = Path.Combine(folder, "legacy.json");
        string ordinary = Path.Combine(folder, "ordinary.json");
        File.WriteAllText(legacy, """{"format":"XYS","version":"0.2.0","types":[],"properties":[],"components":[],"templates":[]}""");
        File.WriteAllText(ordinary, "{}");
        var assets = resources.DiscoverAssets();
        Assert.Equal(ProjectAssetKind.XysPackage, Assert.Single(assets, a => a.SourcePath == legacy).Kind);
        Assert.Equal(ProjectAssetKind.Json, Assert.Single(assets, a => a.SourcePath == ordinary).Kind);
        Assert.Single(resources.QueryAssets(system: ProjectAssetSystem.Xys, directory: folder));
    }

    private static string WriteAsset(string folder, string kind, string id)
    {
        string path = Path.Combine(folder, id + ".xys");
        File.WriteAllText(path, System.Text.Json.JsonSerializer.Serialize(new
        {
            format = "XYS", version = "0.3.0", kind, definition = new { id, name = "测试" }
        }));
        return path;
    }
}