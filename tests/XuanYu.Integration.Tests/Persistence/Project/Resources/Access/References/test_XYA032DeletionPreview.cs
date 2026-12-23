using XuanYu.Editor.Xya;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA032DeletionPreview
{
    [Fact]
    public void ReferencedAssetListsAllExternalOwnersAndDoesNotDelete()
    {
        using var temp = new TestAssetProject();
        var context = new ProjectContext(); context.Create(temp.Root, "测试");
        var resources = context.Resources!;
        string property = resources.CreateXysAsset(temp.Root, "生命值", Asset("property", "property.hp", "\"type\":\"Int32\",\"default\":100"));
        Guid id = resources.ReadIdentity(property)!.Value;
        string a = resources.CreateXysAsset(temp.Root, "生命组件", Asset("component", "cmp.hp", $"\"properties\":[{{\"ref\":\"{id:D}\"}}]"));
        string b = resources.CreateXysAsset(temp.Root, "测试组件", Asset("component", "cmp.other", $"\"properties\":[{{\"ref\":\"{id:D}\"}}]"));
        string block = resources.InspectDeletionBlock([property]) ?? throw new InvalidOperationException("未检测到引用冲突。");
        Assert.Contains("生命组件.xys → 生命值.xys", block);
        Assert.Contains("测试组件.xys → 生命值.xys", block);
        Assert.True(File.Exists(property)); Assert.True(File.Exists(a)); Assert.True(File.Exists(b));
        Assert.Equal(id, resources.ReadIdentity(property));
        Assert.Throws<InvalidDataException>(() => resources.Delete(property));
        Assert.True(File.Exists(property));
        Assert.Null(resources.InspectDeletionBlock([property, a, b]));
        Assert.True(File.Exists(property));
    }

    [Fact]
    public void ReferenceObservationIsReadOnlyAndReportsOverrideProperty()
    {
        Guid property = Guid.NewGuid(), component = Guid.NewGuid(), template = Guid.NewGuid();
        var assets = new Dictionary<Guid, XysAssetDocument>
        {
            [property] = Asset("property", "property.hp", "\"type\":\"Int32\",\"default\":100"),
            [component] = Asset("component", "cmp.hp", $"\"properties\":[{{\"ref\":\"{property:D}\"}}]"),
            [template] = Asset("template", "tpl.unit", $"\"components\":[{{\"ref\":\"{component:D}\",\"values\":{{\"{property:D}\":80}}}}]")
        };
        var package = XysAssetAssembler.AssembleForEditing(assets);
        string original = package.ToJson(); string source = assets[template].ToJson();
        var ids = XysAssetAssembler.InspectDefinitionReferences(package, assets[template], assets);
        Assert.Contains(component, ids); Assert.Contains(property, ids);
        Assert.Equal(original, package.ToJson()); Assert.Equal(source, assets[template].ToJson());
    }

    private static XysAssetDocument Asset(string kind, string id, string fields) =>
        XysAssetDocument.Parse($$"""{"format":"XYS","version":"0.3.0","kind":"{{kind}}","definition":{"id":"{{id}}","name":"测试",{{fields}} } }""");
}