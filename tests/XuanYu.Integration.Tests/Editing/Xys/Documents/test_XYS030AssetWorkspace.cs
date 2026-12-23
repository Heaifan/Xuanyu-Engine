using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.Integration.Tests.Editing.Xys.Documents;

public sealed class test_XYS030AssetWorkspace
{
    private readonly Guid _property = Guid.NewGuid(), _component = Guid.NewGuid(), _template = Guid.NewGuid();

    private Dictionary<Guid, XysAssetDocument> Assets() => new()
    {
        [_property] = Asset("property", "property.hp", "\"type\":\"Int32\",\"default\":100"),
        [_component] = Asset("component", "cmp.hp", $"\"properties\":[{{\"ref\":\"{_property:D}\"}}]"),
        [_template] = Asset("template", "tpl.unit", $"\"components\":[{{\"ref\":\"{_component:D}\",\"values\":{{\"{_property:D}\":80}}}}]")
    };

    private static XysAssetDocument Asset(string kind, string id, string fields) =>
        XysAssetDocument.Parse($$"""{"format":"XYS","version":"0.3.0","kind":"{{kind}}","definition":{"id":"{{id}}","name":"测试",{{fields}} } }""");

    private (XysEditDocument Editor, XysAssetEditDocument Asset) Open(Guid id)
    {
        var assets = Assets(); var asset = new XysAssetEditDocument(assets[id]);
        return (new XysEditDocument(new XysAssetWorkspace(id, asset, assets)), asset);
    }

    [Fact]
    public void PropertyFormUpdatesIndependentSourceAndHistory()
    {
        var (editor, asset) = Open(_property);
        Assert.True(editor.Edit(root => XysResourceEdits.Resource(root, "properties", "property.hp")["default"] = 120));
        Assert.Equal(120, asset.Asset.Definition.GetProperty("default").GetInt32());
        Assert.True(asset.IsDirty);
        Assert.True(editor.Undo());
        Assert.Equal(100, asset.Asset.Definition.GetProperty("default").GetInt32());
        Assert.True(editor.Redo());
        Assert.Equal(120, asset.Asset.Definition.GetProperty("default").GetInt32());
        Assert.Contains("0.3.0", editor.Source);
    }

    [Fact]
    public void ComponentAndTemplateRetainGuidReferences()
    {
        var (component, componentAsset) = Open(_component);
        Assert.True(component.Edit(root => XysResourceEdits.Resource(root, "components", "cmp.hp")["name"] = "生命值组件"));
        Assert.Contains(_property.ToString("D"), componentAsset.Source);
        var (template, templateAsset) = Open(_template);
        Assert.True(template.Edit(root => XysResourceEdits.Resource(root, "templates", "tpl.unit")["components"]![0]!["values"]!["property.hp"] = 90));
        Assert.Contains(_component.ToString("D"), templateAsset.Source);
        Assert.Equal(90, templateAsset.Asset.Definition.GetProperty("components")[0].GetProperty("values").GetProperty(_property.ToString("D")).GetInt32());
    }

    [Fact]
    public void EmptyComponentAndTemplateAcceptExistingDefinitions()
    {
        var assets = Assets();
        assets[_component] = Asset("component", "cmp.hp", "\"properties\":[]");
        assets[_template] = Asset("template", "tpl.unit", "\"components\":[]");
        var component = new XysAssetEditDocument(assets[_component]);
        var editor = new XysEditDocument(new XysAssetWorkspace(_component, component, assets));
        Assert.True(editor.Edit(root => XysV2Edits.AddProperty(XysResourceEdits.Resource(root, "components", "cmp.hp"), "property.hp")));
        Assert.Contains(_property.ToString("D"), component.Source);
        assets[_component] = component.Asset;
        var template = new XysAssetEditDocument(assets[_template]);
        editor = new XysEditDocument(new XysAssetWorkspace(_template, template, assets));
        Assert.True(editor.Edit(root => XysTemplateEdits.Attach(XysResourceEdits.Resource(root, "templates", "tpl.unit"), "cmp.hp")));
        Assert.Contains(_component.ToString("D"), template.Source);
    }

    [Fact]
    public void SourceEditReprojectsAndOtherAssetEditIsRejected()
    {
        var (editor, asset) = Open(_property);
        var raw = JsonNode.Parse(editor.Source)!.AsObject(); raw["definition"]!["name"] = "生命值";
        Assert.True(editor.ApplySource(raw.ToJsonString()));
        Assert.Equal("生命值", JsonNode.Parse(editor.Package.ToJson())!["properties"]![0]!["name"]!.GetValue<string>());
        string before = asset.Source;
        Assert.Throws<InvalidOperationException>(() => editor.Edit(root =>
            XysResourceEdits.Resource(root, "components", "cmp.hp")["name"] = "其他资产"));
        Assert.Equal(before, asset.Source);
    }
}