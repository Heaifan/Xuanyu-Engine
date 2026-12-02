using System.Text.Json.Nodes;
using Xunit;
using XuanYu.Editor.Xys;
using XuanYu.World.Ecs;

namespace XuanYu.Integration.Tests;

public sealed class test_XYS02CPreviewDocument
{
    private const string Source = """
        {"format":"XYS","version":"0.1.0","types":[],"relationTypes":[],"components":[],
         "templates":[{"id":"tpl.child","name":"子实体","components":[]},
                      {"id":"tpl.parent","name":"父实体","components":[],
                       "members":[{"id":"children","name":"成员","template":"tpl.child","count":2}]}]}
        """;

    [Fact]
    public void EditUndoRedoAndSaveLoad_UseRealEcsExpansion()
    {
        var doc = new XysEditDocument(); doc.Open(Source);
        Assert.Equal(3, PreviewCount(doc)); Assert.False(doc.CanUndo);
        doc.Edit(root =>
        {
            var template = XysResourceEdits.Resource(root, "templates", "tpl.parent");
            XysResourceEdits.Find(template["members"]!.AsArray(), "children")["count"] = 4;
        });
        Assert.Equal(5, PreviewCount(doc)); Assert.True(doc.Undo()); Assert.Equal(3, PreviewCount(doc));
        Assert.True(doc.Redo()); Assert.Equal(5, PreviewCount(doc));
        string path = Path.GetTempFileName();
        try
        {
            doc.Save(path); var loaded = new XysEditDocument(); loaded.Open(File.ReadAllText(path));
            Assert.Equal(5, PreviewCount(loaded)); Assert.False(loaded.CanUndo);
        }
        finally { File.Delete(path); }
    }

    private static int PreviewCount(XysEditDocument doc)
    {
        string source = doc.Source;
        var world = new EcsWorld(); doc.Package.Register(world);
        var result = doc.Package.Instantiate(world, "tpl.parent");
        Assert.Equal(world.Count, result.Instances.Count); Assert.Equal(source, doc.Source);
        return world.Count;
    }
}