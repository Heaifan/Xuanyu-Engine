using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed partial class test_XYL02CR01CModelAssets
{
    private static XylModelDefinition Basic(string expression = "x*2") => new("计算",
        [new("x", XylValue.FromNumber(3))], [new("y", expression)]);

    private static XylCompositeDefinition Composite(Guid dependency)
    {
        Guid step = Guid.NewGuid();
        return new("组合", [new("x", XylValue.FromNumber(4))],
            [new(step, dependency, "引用", [new("x", new(null, "x"))])], [new("y", new(step, "y"))]);
    }

    [Fact]
    public void NestedModelsKeepIdentityAfterMoveAndProjectReopen()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        string basic = resources.CreateXylModel("Basic", Basic()); Guid id = resources.ReadIdentity(basic)!.Value;
        string inner = resources.CreateXylCompositeModel("Inner", Composite(id));
        Guid innerId = resources.ReadIdentity(inner)!.Value;
        string outer = resources.CreateXylCompositeModel("Outer", Composite(innerId));
        Guid outerId = resources.ReadIdentity(outer)!.Value;
        Assert.Equal(8d, resources.OpenXylModel(outer).Model.Evaluate()["y"].AsNumber());
        string source = File.ReadAllText(basic);
        string moved = resources.Move(basic, resources.CreateDirectory(temp.Root, "Other"), "Renamed");
        Assert.Equal(source, File.ReadAllText(moved)); Assert.Equal(id, resources.ReadIdentity(moved));
        Assert.Contains(moved, ProjectWorkspaceScope.VisiblePaths(resources.RefreshCatalog(), ProjectResourceScope.Simulation));
        context.Close(); context.Open(temp.Root); resources = context.Resources!;
        Assert.Equal(3, resources.XylModelFiles().Count);
        Assert.Equal(8d, resources.LoadXylModel(outerId).Evaluate()["y"].AsNumber());
        var restored = Assert.IsType<XylCompiledCompositeModel>(resources.OpenXylModel(inner).Model);
        Assert.Equal(id, Assert.Single(restored.Definition.Steps).ModelId);
        Assert.Equal(moved, resources.UpdateXylModel(id, Basic("x*3")));
        Assert.Equal(12d, resources.LoadXylModel(outerId).Evaluate()["y"].AsNumber());
        Assert.Equal(id, resources.ReadIdentity(moved));
    }

    [Fact]
    public void CopyHasNewIdentityAndOriginalDependency()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        string basic = resources.CreateXylModel("Basic", Basic()); Guid id = resources.ReadIdentity(basic)!.Value;
        string inner = resources.CreateXylCompositeModel("Inner", Composite(id));
        string copy = resources.Copy(inner, Path.GetDirectoryName(inner)!, "Copy");
        Assert.EndsWith(ProjectResources.XylCompositeModelExtension, copy);
        var original = resources.OpenXylModel(inner); var duplicated = resources.OpenXylModel(copy);
        Assert.NotEqual(original.AssetId, duplicated.AssetId);
        var model = Assert.IsType<XylCompiledCompositeModel>(duplicated.Model);
        Assert.Equal(id, Assert.Single(model.Definition.Steps).ModelId);
        resources.UpdateXylCompositeModel(duplicated.AssetId, Composite(id) with { Name = "新定义" });
        Assert.Equal("组合", Assert.IsType<XylCompiledCompositeModel>(resources.LoadXylModel(original.AssetId)).Definition.Name);
    }

    [Fact]
    public void ModelExtensionCannotBeChangedByRenameOrCopy()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        string path = resources.CreateXylModel("Basic", Basic());
        Assert.Throws<ArgumentException>(() => resources.Rename(path, "Bad.json"));
        Assert.Throws<ArgumentException>(() => resources.Copy(path, Path.GetDirectoryName(path)!, "Bad.json"));
        Assert.True(File.Exists(path));
    }
}