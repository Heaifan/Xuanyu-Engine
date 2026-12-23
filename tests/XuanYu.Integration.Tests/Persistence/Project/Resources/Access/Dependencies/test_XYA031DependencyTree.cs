using XuanYu.Editor.Xya;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.Integration.Tests.Persistence.Project.Resources.Access.Dependencies;

public sealed class test_XYA031DependencyTree
{
    [Fact]
    public void SharedAssetsAppearUnderEachEntityWithoutDuplicateRoots()
    {
        Guid property = Guid.NewGuid(), component = Guid.NewGuid(), friendly = Guid.NewGuid(), enemy = Guid.NewGuid();
        var tree = XysProjectDependencies.Create(new[]
        {
            new XysProjectDependencies.Asset("hp", property, Asset("property", "property.hp", "\"type\":\"Int32\"")),
            new XysProjectDependencies.Asset("health", component, Asset("component", "cmp.health", $"\"properties\":[{{\"ref\":\"{property:D}\"}}]")),
            new XysProjectDependencies.Asset("friendly", friendly, Asset("template", "tpl.friendly", $"\"components\":[{{\"ref\":\"{component:D}\"}}]")),
            new XysProjectDependencies.Asset("enemy", enemy, Asset("template", "tpl.enemy", $"\"components\":[{{\"ref\":\"{component:D}\"}}]")),
            new XysProjectDependencies.Asset("unused", Guid.NewGuid(), Asset("property", "property.unused", "\"type\":\"Int32\""))
        });
        var roots = tree.Build(_ => true);
        Assert.Equal(new[] { "friendly", "enemy", "unused" }, roots.Select(n => n.Path));
        foreach (var entity in roots.Take(2))
        {
            var use = Assert.Single(entity.Children);
            Assert.Equal("health", use.Path);
            Assert.Equal("hp", Assert.Single(use.Children).Path);
        }
        var filtered = tree.Build(p => p == "hp");
        Assert.Equal(new[] { "friendly", "enemy" }, filtered.Select(n => n.Path));
        Assert.All(filtered, n => Assert.Equal("hp", Assert.Single(Assert.Single(n.Children).Children).Path));
    }

    [Fact]
    public void CycleAndMissingTargetDoNotHideAllAssets()
    {
        var tree = new ProjectDependencyTree(new Dictionary<string, string[]>
        {
            ["a"] = ["b"], ["b"] = ["a", "missing"]
        });
        var root = Assert.Single(tree.Build(_ => true));
        Assert.Equal("a", root.Path);
        Assert.Empty(Assert.Single(Assert.Single(root.Children).Children).Children);
    }

    [Fact]
    public void MissingGuidDoesNotResolveToOtherProperty()
    {
        var id = Guid.NewGuid();
        var component = Asset("component", "cmp.health", $"\"properties\":[{{\"ref\":\"{id:D}\"}}]");
        var tree = XysProjectDependencies.Create(new[]
        {
            new XysProjectDependencies.Asset("wrong", Guid.NewGuid(), Asset("property", "property.hp", "\"type\":\"Int32\"")),
            new XysProjectDependencies.Asset("component", Guid.NewGuid(), component)
        });
        Assert.All(tree.Build(_ => true), n => Assert.Empty(n.Children));
        Assert.Equal(2, tree.Build(_ => true).Count);
    }

    private static XysAssetDocument Asset(string kind, string id, string fields) =>
        XysAssetDocument.Parse($$"""{"format":"XYS","version":"0.3.0","kind":"{{kind}}","definition":{"id":"{{id}}","name":"测试",{{fields}} } }""");
}