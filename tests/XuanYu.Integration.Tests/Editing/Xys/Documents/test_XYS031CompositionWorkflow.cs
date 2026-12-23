using XuanYu.Editor.Xys;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.Integration.Tests.Editing.Xys.Documents;

public sealed class test_XYS031CompositionWorkflow
{
    [Fact]
    public void PropertyComponentAndTemplateKeepGuidReferencesAndLocalOverrides()
    {
        Guid propertyId = Guid.NewGuid(), componentId = Guid.NewGuid(), templateId = Guid.NewGuid();
        var assets = new Dictionary<Guid, XysAssetDocument>
        {
            [propertyId] = Asset("property", "property.hp", "\"type\":\"Int32\",\"default\":100"),
            [componentId] = Asset("component", "cmp.health", "\"properties\":[]"),
            [templateId] = Asset("template", "tpl.unit", "\"components\":[]")
        };

        var component = new XysAssetEditDocument(assets[componentId]);
        var componentEditor = new XysEditDocument(new XysAssetWorkspace(componentId, component, assets));
        Assert.True(componentEditor.Edit(root =>
            XysV2Edits.AddProperty(XysResourceEdits.Resource(root, "components", "cmp.health"), "property.hp")));
        assets[componentId] = component.Asset;
        Assert.Equal(propertyId.ToString("D"),
            component.Asset.Definition.GetProperty("properties")[0].GetProperty("ref").GetString());

        var template = new XysAssetEditDocument(assets[templateId]);
        var templateEditor = new XysEditDocument(new XysAssetWorkspace(templateId, template, assets));
        Assert.True(templateEditor.Edit(root =>
        {
            var definition = XysResourceEdits.Resource(root, "templates", "tpl.unit");
            XysTemplateEdits.Attach(definition, "cmp.health");
            XysTemplateEdits.SetValue(definition, "cmp.health", "property.hp", System.Text.Json.Nodes.JsonValue.Create(80), false);
        }));

        var use = template.Asset.Definition.GetProperty("components")[0];
        Assert.Equal(componentId.ToString("D"), use.GetProperty("ref").GetString());
        Assert.Equal(80, use.GetProperty("values").GetProperty(propertyId.ToString("D")).GetInt32());
        Assert.Equal(100, assets[propertyId].Definition.GetProperty("default").GetInt32());

        using var package = System.Text.Json.JsonDocument.Parse(templateEditor.Package.ToJson());
        Assert.Equal("cmp.health", package.RootElement.GetProperty("templates")[0]
            .GetProperty("components")[0].GetProperty("ref").GetString());
        Assert.Equal(80, package.RootElement.GetProperty("templates")[0]
            .GetProperty("components")[0].GetProperty("values").GetProperty("property.hp").GetInt32());
        Assert.True(templateEditor.Undo());
        Assert.Empty(template.Asset.Definition.GetProperty("components").EnumerateArray());
        Assert.True(templateEditor.Redo());
    }

    private static XysAssetDocument Asset(string kind, string id, string fields) =>
        XysAssetDocument.Parse($$"""{ "format":"XYS","version":"0.3.0","kind":"{{kind}}","definition":{"id":"{{id}}","name":"测试",{{fields}} } }""");
}