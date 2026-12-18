using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYSUXR01ContextCreation
{
    [Fact]
    public void CreateFromEntityThenComponentPreservesReferencesAndHistory()
    {
        var document = new XysEditDocument();
        var template = XysResourceEdits.Create("templates", "资源仓库_A");
        string templateId = XysResourceEdits.Id(template);
        Assert.True(document.Edit(root => root["templates"]!.AsArray().Add(template)));
        var component = XysV2Edits.NewComponent("仓储数据");
        string componentId = XysResourceEdits.Id(component);
        Assert.True(document.Edit(root => XysV2Edits.CreateAndAttachComponent(root, templateId, component)));
        Assert.Equal(componentId, Assert.Single(document.Package.Templates[templateId].Components).Component.Schema.Id);
        var property = XysV2Edits.NewProperty();
        property["name"] = "库存数量"; property["default"] = 70;
        string propertyId = XysResourceEdits.Id(property);
        Assert.True(document.Edit(root => XysV2Edits.CreateAndAttachProperty(root, componentId, property)));
        Assert.True(document.Package.Components[componentId].Fields.ContainsKey(propertyId));
        Assert.True(document.Package.Properties.ContainsKey(propertyId));
        Assert.True(document.Undo());
        Assert.Empty(document.Package.Properties);
        Assert.Empty(document.Package.Components[componentId].Fields);
        Assert.True(document.Undo());
        Assert.Empty(document.Package.Components);
        Assert.Empty(document.Package.Templates[templateId].Components);
        Assert.True(document.Redo());
        Assert.True(document.Redo());
        var restored = new XysEditDocument(); restored.Open(document.Source);
        Assert.Equal(componentId, Assert.Single(restored.Package.Templates[templateId].Components).Component.Schema.Id);
        Assert.True(restored.Package.Components[componentId].Fields.ContainsKey(propertyId));
        var source = JsonNode.Parse(restored.Source)!.AsObject();
        Assert.Equal(70d, XysResourceEdits.Resource(source, "properties", propertyId)["default"]!.GetValue<double>());
    }

    [Fact]
    public void SharedComponentCreationUpdatesBothTemplatesAndInvalidEditIsAtomic()
    {
        var document = new XysEditDocument();
        var first = XysResourceEdits.Create("templates", "仓库 A");
        var second = XysResourceEdits.Create("templates", "仓库 B");
        string firstId = XysResourceEdits.Id(first), secondId = XysResourceEdits.Id(second);
        document.Edit(root => { root["templates"]!.AsArray().Add(first); root["templates"]!.AsArray().Add(second); });
        var component = XysV2Edits.NewComponent("仓储数据");
        string componentId = XysResourceEdits.Id(component);
        document.Edit(root => XysV2Edits.CreateAndAttachComponent(root, firstId, component));
        document.Edit(root => XysTemplateEdits.Attach(XysResourceEdits.Resource(root, "templates", secondId), componentId));
        var property = XysV2Edits.NewProperty();
        string propertyId = XysResourceEdits.Id(property);
        document.Edit(root => XysV2Edits.CreateAndAttachProperty(root, componentId, property));
        Assert.Single(document.Package.Components);
        Assert.Single(document.Package.Properties);
        foreach (var template in document.Package.Templates.Values)
            Assert.True(Assert.Single(template.Components).Component.Fields.ContainsKey(propertyId));
        string before = document.Source;
        var invalid = XysV2Edits.NewProperty(); invalid["default"] = "not a number";
        Assert.Throws<InvalidDataException>(() => document.Edit(root => XysV2Edits.CreateAndAttachProperty(root, componentId, invalid)));
        Assert.Equal(before, document.Source);
        Assert.True(document.Undo());
        Assert.Empty(document.Package.Properties);
        Assert.Empty(document.Package.Components[componentId].Fields);
        Assert.Equal(2, document.Package.Templates.Count);
    }
}