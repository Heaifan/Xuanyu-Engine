using System.Text.Json;
using XuanYu.Editor.Xya;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA030XysAssembly
{
    [Fact]
    public void CrossDirectoryAssetsInstantiateNestedEntities()
    {
        using var temp = new TestAssetProject();
        var context = new ProjectContext();
        context.Create(temp.Root, "测试");
        var resources = context.Resources!;
        string data = resources.CreateDirectory(temp.Root, "数据");
        string units = resources.CreateDirectory(temp.Root, "单位");
        Guid type = Create(resources, data, "状态", "valueType", new
        {
            id = "type.state", name = "状态", kind = "enum",
            members = new[] { new { id = "ready", name = "就绪", value = 1 } }
        });
        Guid state = Create(resources, data, "状态属性", "property", new
        { id = "property.state", name = "状态", type, @default = "ready" });
        Guid hp = Create(resources, data, "生命", "property", new
        { id = "property.hp", name = "生命", type = "Int32", @default = 100 });
        Guid target = Create(resources, data, "目标", "property", new
        { id = "property.target", name = "目标", type = "TemplateRef", @default = (string?)null });
        Guid component = Create(resources, units, "组件", "component", new
        {
            id = "cmp.unit", name = "单位", properties = new[] { new { @ref = hp }, new { @ref = state }, new { @ref = target } }
        });
        Guid child = Create(resources, units, "成员", "template", new
        { id = "tpl.child", name = "成员", components = new[] { new { @ref = component } } });
        Guid root = Create(resources, data, "组合", "template", new
        {
            id = "tpl.root", name = "组合", components = new[] { new { @ref = component, values = new Dictionary<string, Guid> { [target.ToString("D")] = child } } },
            members = new[] { new { id = "child", name = "成员", template = child, overrides = new
            { values = new Dictionary<string, object> { [component.ToString("D")] = new Dictionary<string, int> { [hp.ToString("D")] = 80 } } } } }
        });
        var package = resources.AssembleXysTemplate(root);
        var world = new EcsWorld();
        package.Register(world);
        var result = package.Instantiate(world, "tpl.root");
        Assert.Equal(2, world.Count);
        Assert.Equal(100, world.GetDynamic<int>(result.Root, "cmp.unit", "property.hp"));
        Assert.Equal(80, world.GetDynamic<int>(result.Instances[1].Entity, "cmp.unit", "property.hp"));
        Assert.Equal("tpl.child", world.GetDynamic<string>(result.Root, "cmp.unit", "property.target"));
        Assert.Equal("ready", world.GetDynamic<string>(result.Root, "cmp.unit", "property.state"));
        Assert.Contains(component.ToString("D"), resources.ReadXysAsset(resources.ResolveAsset(child)!.SourcePath).ToJson());
    }

    [Fact]
    public void MissingRootIsRejected()
    {
        using var temp = new TestAssetProject();
        var context = new ProjectContext();
        context.Create(temp.Root, "测试");
        Assert.Throws<InvalidDataException>(() => context.Resources!.AssembleXysTemplate(Guid.NewGuid()));
    }

    private static Guid Create(ProjectResources resources, string folder, string name, string kind, object definition)
    {
        var document = XysAssetDocument.Parse(JsonSerializer.Serialize(new
        { format = "XYS", version = "0.3.0", kind, definition }));
        return resources.ReadIdentity(resources.CreateXysAsset(folder, name, document))!.Value;
    }
}