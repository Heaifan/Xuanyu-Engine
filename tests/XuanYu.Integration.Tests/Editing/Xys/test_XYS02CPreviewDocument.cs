using Xunit;
using XuanYu.Editor.Xys;
using XuanYu.World.Ecs;

namespace XuanYu.Integration.Tests;

public sealed class test_XYS02CPreviewDocument
{
    private const string Source = """
        {
        "format":"XYS",
        "version":"0.2.0",
        "types":[],
        "properties":[],
        "components":[],
        "templates":[
        {"id":"tpl.child","name":"子实体","components":[]},
        {"id":"tpl.parent","name":"父实体","components":[],"members":[{"id":"a","name":"成员","template":"tpl.child"},{"id":"b","name":"成员","template":"tpl.child"}]}
        ]
        }
        """;
    [Fact]
    public void EditUndoRedoAndSaveLoad_UseRealEcsExpansion()
    {
        var doc = new XysEditDocument(); doc.Open(Source);
        Assert.Equal(3, PreviewCount(doc)); Assert.False(doc.CanUndo);
        doc.Edit(root => XysV2Edits.AddMembers(XysResourceEdits.Resource(root,"templates","tpl.parent"),"tpl.child","成员",2));
        Assert.Equal(5, PreviewCount(doc)); Assert.True(doc.Undo()); Assert.Equal(3, PreviewCount(doc));
        Assert.True(doc.Redo()); Assert.Equal(5, PreviewCount(doc));
        string path = Path.GetTempFileName();
        try { doc.Save(path); var loaded = new XysEditDocument(); loaded.Open(File.ReadAllText(path));
            Assert.Equal(5, PreviewCount(loaded)); Assert.False(loaded.CanUndo); }
        finally { File.Delete(path); }
    }
    private static int PreviewCount(XysEditDocument doc)
    {
        string source = doc.Source; var world = new EcsWorld(); doc.Package.Register(world);
        var result = doc.Package.Instantiate(world,"tpl.parent");
        Assert.Equal(world.Count,result.Instances.Count); Assert.Equal(source,doc.Source); return world.Count;
    }
}