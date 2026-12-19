using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYARes01AssetQuery
{
    [Fact]
    public void QueriesByKindSystemAndDirectory()
    {
        using var temp = new TestAssetProject();
        var context = new ProjectContext();
        context.Create(temp.Root, "测试");
        var resources = context.Resources!;
        string player = resources.CreateDirectory(temp.Root, "Player");
        string enemy = resources.CreateDirectory(temp.Root, "PlayerEnemy");
        string nested = resources.CreateDirectory(player, "Nested");
        string a = Path.Combine(player, "a.json");
        string b = Path.Combine(enemy, "b.json");
        string c = Path.Combine(nested, "c.json");
        string model = Path.Combine(player, "model.xymdl");
        foreach (string path in new[] { a, b, c }) File.WriteAllText(path, "{\"format\":\"XYS\"}");
        File.WriteAllText(model, "{}");
        var all = resources.QueryAssets(system: ProjectAssetSystem.Xys);
        Assert.Contains(all, asset => asset.SourcePath == a);
        Assert.Contains(all, asset => asset.SourcePath == b);
        Assert.Contains(all, asset => asset.SourcePath == c);
        var scoped = resources.QueryAssets(ProjectAssetKind.XysPackage, ProjectAssetSystem.Xys, player);
        Assert.Equal(2, scoped.Count);
        Assert.Contains(scoped, asset => asset.SourcePath == a);
        Assert.Contains(scoped, asset => asset.SourcePath == c);
        Assert.DoesNotContain(scoped, asset => asset.SourcePath == b);
        Assert.Single(resources.QueryAssets(system: ProjectAssetSystem.Xyl, directory: player),
            asset => asset.SourcePath == model);
        Assert.Empty(resources.QueryAssets(ProjectAssetKind.XysPackage, ProjectAssetSystem.Xyl, player));
        Assert.False(File.Exists(a + ".asset-id"));
        Assert.Throws<ArgumentException>(() => resources.QueryAssets(directory: ".."));
    }
}