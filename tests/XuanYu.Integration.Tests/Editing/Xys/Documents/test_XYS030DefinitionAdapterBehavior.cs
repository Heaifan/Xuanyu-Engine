using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.Integration.Tests.Editing.Xys.Documents;

public sealed class test_XYS030DefinitionAdapterBehavior
{
    [Fact]
    public void ReadDefinition_ReturnsDetachedJson()
    {
        var document = CreateDocument();
        var adapter = new XysAssetDefinitionAdapter(document);
        var definition = adapter.ReadDefinition();
        definition["name"] = "读取副本";
        Assert.Equal("原始名称", JsonNode.Parse(document.Source)!["definition"]!["name"]!.GetValue<string>());
    }

    [Fact]
    public void ApplyDefinition_RecordsUndoAndRedo()
    {
        var document = CreateDocument();
        var adapter = new XysAssetDefinitionAdapter(document);
        var definition = adapter.ReadDefinition();
        definition["name"] = "修改名称";
        Assert.True(adapter.ApplyDefinition(definition));
        Assert.Equal("修改名称", JsonNode.Parse(document.Source)!["definition"]!["name"]!.GetValue<string>());
        Assert.True(document.Undo());
        Assert.Equal("原始名称", JsonNode.Parse(document.Source)!["definition"]!["name"]!.GetValue<string>());
        Assert.True(document.Redo());
        Assert.Equal("修改名称", JsonNode.Parse(document.Source)!["definition"]!["name"]!.GetValue<string>());
    }

    [Fact]
    public void ApplyDefinition_RejectsDefinitionIdChange()
    {
        var document = CreateDocument();
        var adapter = new XysAssetDefinitionAdapter(document);
        var definition = adapter.ReadDefinition();
        definition["id"] = "property.changed";
        Assert.Throws<InvalidOperationException>(() => adapter.ApplyDefinition(definition));
        Assert.Equal("property.r01.name", document.Asset.Id);
    }

    private static XysAssetEditDocument CreateDocument() => new(
        XysAssetDocument.Parse("""
            {"format":"XYS","version":"0.3.0","kind":"property","definition":{"id":"property.r01.name","name":"原始名称"}}
            """));
}