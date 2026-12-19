using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using XuanYu.World;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed partial class test_XYR02S03B04C
{
    [Fact]
    public void CatalogUsesActualSchemaAndRejectsAmbiguousComponents()
    {
        using var temp = new TestAssetProject(); var project = new ProjectContext();
        project.Create(temp.Root, "Project"); var resources = project.Resources!;
        AddPackage(resources, "one.json"); var registry = resources.CreateXyrWorkflowRegistry();
        var fields = registry.Get("xys.read").XysComponents!["cmp.data"].Fields;
        Assert.True(XyrXysValueBinding.IsSupported(fields["property.amount"]));
        Assert.True(XyrXysValueBinding.IsSupported(fields["property.flag"]));
        Assert.False(XyrXysValueBinding.IsSupported(fields["property.large"]));
        var world = new WorldScene();
        Guid entity = Assert.Single(world.DeployXys(XysPackage.Parse(Source), "tpl.item", default).Instances).Guid;
        var catalog = registry.Get("xys.read").XysComponents!;
        var component = Assert.Single(XyrXysFieldSelection.Components(world, entity, catalog));
        Assert.Equal(new[] { "property.amount", "property.flag" },
            XyrXysFieldSelection.Fields(component, catalog).Select(f => f.Id));
        Assert.Throws<NotSupportedException>(() => resources.CreateXyrWorkflow("Invalid",
            [Field("xys.read", Guid.NewGuid(), "property.large", "name", "x")]));
        resources.Move(AddPackage(resources, "two.json"), resources.CreateDirectory(temp.Root, "Supply"));
        var messages = new List<string>();
        var duplicate = resources.CreateXyrWorkflowRegistry(messages.Add);
        Assert.DoesNotContain(duplicate.Instructions, i => i.Id == "xys.read");
        Assert.Contains(messages, m => m.Contains("cmp.data", StringComparison.Ordinal));
        Assert.Throws<ArgumentException>(() => resources.CreateXyrWorkflow("Ambiguous",
            [Field("xys.read", Guid.NewGuid(), "property.amount", "name", "x")]));
    }
}