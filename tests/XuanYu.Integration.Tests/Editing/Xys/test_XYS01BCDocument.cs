using System.Text.Json.Nodes;
using Xunit;
using XuanYu.Editor.Xys;
using XuanYu.World.Ecs;

namespace XuanYu.Integration.Tests;

public sealed class test_XYS01BCDocument
{
    internal const string Source = """
        {"format":"XYS","version":"0.1.0","types":[],"relationTypes":[],
        "components":[{"id":"cmp.data","name":"数据","fields":[{"id":"a","name":"A","type":"Float64","default":1},{"id":"b","name":"B","type":"Bool","default":true}]}],
        "templates":[{"id":"tpl.object","name":"对象","components":[{"ref":"cmp.data"}]}]}
        """;
    [Fact]
    public void SourceAndGuiShareHistoryAndRealEcs()
    {
        var doc = new XysEditDocument(); Assert.True(doc.ApplySource(Source));
        doc.Edit(root => XysResourceEdits.Find(XysResourceEdits.Resource(root, "components", "cmp.data")["fields"]!.AsArray(), "a")["default"] = 12);
        Assert.Equal(12d, doc.Package.Components["cmp.data"].Fields["a"].DefaultValue);
        Assert.True(doc.Undo()); Assert.Equal(1d, doc.Package.Components["cmp.data"].Fields["a"].DefaultValue);
        Assert.True(doc.Redo()); var world = new EcsWorld(); doc.Package.Register(world);
        var id = doc.Package.InstantiateBase(world, "tpl.object");
        Assert.Equal(12d, world.GetDynamic<double>(id, "cmp.data", "a"));
        Assert.True(doc.Undo()); Assert.True(doc.Undo()); Assert.Empty(doc.Package.Components);
    }
    [Fact]
    public void InvalidSourceOrGuiEditNeverReplacesValidPackage()
    {
        var doc = new XysEditDocument(); doc.Open(Source); var original = doc.Package;
        Assert.Throws<InvalidDataException>(() => doc.ApplySource("{"));
        Assert.Throws<InvalidDataException>(() => doc.Edit(root => root["components"]!.AsArray().Clear()));
        Assert.Same(original, doc.Package); Assert.False(doc.CanUndo);
    }
    [Fact]
    public void ReorderRenameAndFileRoundTripPreserveIds()
    {
        var doc = new XysEditDocument(); doc.Open(Source);
        doc.Edit(root => { var list = XysResourceEdits.Resource(root, "components", "cmp.data")["fields"]!.AsArray();
            XysResourceEdits.Move(list, "b", -1); XysResourceEdits.Find(list, "a")["name"] = "重命名"; });
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try { doc.Save(path); var loaded = new XysEditDocument(); loaded.Open(File.ReadAllText(path));
            Assert.True(JsonNode.DeepEquals(JsonNode.Parse(doc.Source), JsonNode.Parse(loaded.Source)));
            Assert.Equal(new[] { "b", "a" }, loaded.Package.Components["cmp.data"].Fields.Keys.ToArray());
            Assert.Equal("重命名", loaded.Package.Components["cmp.data"].Fields["a"].Name); }
        finally { File.Delete(path); }
    }
}