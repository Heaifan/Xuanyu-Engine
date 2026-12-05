using XuanYu.Editor.Preview;
using XuanYu.Editor.Preview.Persistence;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYS02BR01Fields
{
    private const string Source = """
        {"format":"XYS","version":"0.2.0","types":[],"properties":[
        {"id":"property.n","name":"数值","type":"Int32","default":1},
        {"id":"property.flag","name":"状态","type":"Bool","default":false},
        {"id":"property.long","name":"长整数","type":"Int64","default":"0"}],
        "components":[{"id":"cmp.data","name":"数据","properties":[{"ref":"property.n"},
        {"ref":"property.flag"},{"ref":"property.long"}]}],"templates":[
        {"id":"tpl.item","name":"成员","components":[{"ref":"cmp.data"}]},
        {"id":"tpl.group","name":"小组","components":[],"members":[
        {"id":"a","name":"甲","template":"tpl.item"},{"id":"b","name":"乙","template":"tpl.item"}]}]}
        """;

    [Fact]
    public void EditingUsesRealEcsHistoryAndDoesNotChangeOtherInstances()
    {
        using var project = new TestAssetProject();
        var scene = new PreviewScene(project.Root);
        var package = XysPackage.Parse(Source); string original = package.ToJson();
        var result = scene.DeployXys(package, "tpl.group", default);
        Guid parent = result.Instances[0].Guid, a = result.Instances[1].Guid, b = result.Instances[2].Guid;
        Assert.Empty(scene.World.GetXysComponents(parent));
        var component = Assert.Single(scene.World.GetXysComponents(a));
        var field = component.Fields["property.n"];
        int changes = 0; scene.ContentChanged += () => changes++;
        Assert.NotNull(scene.EditXysField(a, component, field, "false"));
        Assert.NotNull(scene.EditXysField(a, component, field, "2147483648"));
        Assert.Null(scene.EditXysField(a, component, field, "1"));
        Assert.Equal(0, changes); Assert.False(scene.CanUndoTransform);
        Assert.Null(scene.EditXysField(a, component, field, "99"));
        Assert.Equal(99, scene.World.GetXysValue<int>(a, "cmp.data", "property.n"));
        Assert.Equal(1, scene.World.GetXysValue<int>(b, "cmp.data", "property.n"));
        Assert.Equal(1, changes);
        scene.UndoTransform(); Assert.Equal(1, scene.World.GetXysValue<int>(a, "cmp.data", "property.n"));
        scene.RedoTransform(); Assert.Equal(99, scene.World.GetXysValue<int>(a, "cmp.data", "property.n"));
        Assert.Equal(3, changes); Assert.Equal(original, package.ToJson());
        Assert.Equal(parent, scene.World.GetOrganizationParent(a));
    }

    [Fact]
    public void EditedFieldsSurviveSceneReloadAndAreEditableAgain()
    {
        using var project = new TestAssetProject();
        var scene = new PreviewScene(project.Root);
        Guid id = scene.DeployXys(XysPackage.Parse(Source), "tpl.item", default).Instances[0].Guid;
        var component = Assert.Single(scene.World.GetXysComponents(id));
        Assert.Null(scene.EditXysField(id, component, component.Fields["property.flag"], "true"));
        Assert.Null(scene.EditXysField(id, component, component.Fields["property.long"], "\"9223372036854775807\""));
        string path = Path.Combine(project.Root, "Fields.xyscene");
        SceneFile.Save(scene, path);
        var loaded = new PreviewScene(project.Root); SceneFile.Load(loaded, path);
        Assert.True(loaded.World.GetXysValue<bool>(id, "cmp.data", "property.flag"));
        Assert.Equal(long.MaxValue, loaded.World.GetXysValue<long>(id, "cmp.data", "property.long"));
        Assert.False(loaded.CanUndoTransform);
        var restored = Assert.Single(loaded.World.GetXysComponents(id));
        Assert.Null(loaded.EditXysField(id, restored, restored.Fields["property.n"], "7"));
        Assert.Equal(7, loaded.World.GetXysValue<int>(id, "cmp.data", "property.n"));
    }
}