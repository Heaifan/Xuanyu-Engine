using System.Text.Json;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR02S03B05ESupplyAssets
{
    [Theory]
    [InlineData(20, 80, 100, 30, 20)]
    [InlineData(100, 95, 100, 30, 5)]
    [InlineData(100, 20, 100, 30, 30)]
    [InlineData(0, 20, 100, 30, 0)]
    [InlineData(100, 100, 100, 30, 0)]
    public void IndependentAssetsAssembleAndModelEvaluates(
        int stock, int inventory, int capacity, int demand, int expected)
    {
        using var temp = new TestAssetProject();
        var context = new ProjectContext();
        context.Create(temp.Root, "Supply");
        var resources = context.Resources!;
        string supply = resources.CreateDirectory(temp.Root, "Supply");
        string data = resources.CreateDirectory(supply, "Data");
        string models = resources.CreateDirectory(supply, "Models");
        resources.SetFolderBinding(data, FolderSystem.Xys);
        resources.SetFolderBinding(models, FolderSystem.Xyl);
        Guid stockId = Property(resources, data, "stock", stock);
        Guid inventoryId = Property(resources, data, "inventory", inventory);
        Guid capacityId = Property(resources, data, "capacity", capacity);
        Guid demandId = Property(resources, data, "demand", demand);
        Guid component = Create(resources, data, "SupplyComponent", "component", new
        {
            id = "cmp.supply", name = "SupplyComponent",
            properties = new[] { stockId, inventoryId, capacityId, demandId }.Select(id => new { @ref = id }).ToArray()
        });
        Guid template = Create(resources, data, "SupplyUnit", "template", new
        {
            id = "tpl.supply", name = "SupplyUnit", components = new[] { new { @ref = component } }
        });
        var package = resources.AssembleXysTemplate(template);
        var world = new EcsWorld();
        package.Register(world);
        var entity = package.Instantiate(world, "tpl.supply").Root;
        string path = resources.CreateXylMathModel("SupplyTransfer", XylMathModelJson.Deserialize("""
            {"name":"SupplyTransfer","inputs":{"stock":0,"inventory":0,"capacity":0,"demand":0},
             "formulas":{"transfer":"max(0,min(stock,min(demand,capacity-inventory)))"},"outputs":["transfer"]}
            """), models);
        Guid modelId = resources.ReadIdentity(path)!.Value;
        var model = resources.LoadXylModel(modelId);
        var inputs = new Dictionary<string, XylValue>();
        foreach (string key in new[] { "stock", "inventory", "capacity", "demand" })
            inputs.Add(key, XylValue.FromNumber(world.GetDynamic<int>(entity, "cmp.supply", "property." + key)));
        Assert.Equal((double)expected, model.Evaluate(inputs)["transfer"].AsNumber());
        Assert.Equal(stock, world.GetDynamic<int>(entity, "cmp.supply", "property.stock"));
        Assert.Equal(inventory, world.GetDynamic<int>(entity, "cmp.supply", "property.inventory"));
    }

    private static Guid Property(ProjectResources resources, string folder, string name, int value) =>
        Create(resources, folder, name, "property", new
        { id = "property." + name, name, type = "Int32", @default = value });

    private static Guid Create(ProjectResources resources, string folder, string name, string kind, object definition)
    {
        var document = XysAssetDocument.Parse(JsonSerializer.Serialize(new
        { format = "XYS", version = "0.3.0", kind, definition }));
        return resources.ReadIdentity(resources.CreateXysAsset(folder, name, document))!.Value;
    }
}