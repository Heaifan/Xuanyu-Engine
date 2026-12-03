using Xunit;
using System.Collections.Immutable;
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
    [Fact]
    public void NestedPreview_ReadsIndependentFinalValuesWithoutEditingDocument()
    {
        const string source = """
            {"format":"XYS","version":"0.2.0","types":[
            {"id":"type.person","name":"Person","kind":"struct","fields":[{"id":"age","name":"Age","type":"Int32","default":18}]},
            {"id":"type.role","name":"Role","kind":"enum","members":[{"id":"worker","name":"Worker","value":0}]}],
            "properties":[{"id":"property.person","name":"Person","type":"type.person","default":{}},
            {"id":"property.role","name":"Role","type":"type.role","default":"worker"}],
            "components":[{"id":"cmp.person","name":"Person","properties":[{"ref":"property.person"},{"ref":"property.role"}]}],
            "templates":[{"id":"tpl.person","name":"Person","components":[{"ref":"cmp.person","values":{"property.person":{"age":20}}}]},
            {"id":"tpl.group","name":"Group","components":[],"members":[
            {"id":"a","name":"A","template":"tpl.person","overrides":{"values":{"cmp.person":{"property.person":{"age":24}}}}},
            {"id":"b","name":"B","template":"tpl.person"}]},
            {"id":"tpl.root","name":"Root","components":[],"members":[{"id":"g1","name":"G1","template":"tpl.group"},{"id":"g2","name":"G2","template":"tpl.group"}]}]}
            """;
        var doc = new XysEditDocument(); doc.Open(source); string before = doc.Source;
        var world = new EcsWorld(); doc.Package.Register(world);
        var result = doc.Package.Instantiate(world, "tpl.root");
        Assert.Equal(7, world.Count); Assert.Equal(7, result.Instances.Count);
        var groups = result.Instances.Where(i => i.Parent == result.Root).ToArray(); Assert.Equal(2, groups.Length);
        var guids = new HashSet<Guid>();
        foreach (var group in groups)
        {
            var children = result.Instances.Where(i => i.Parent == group.Entity).ToArray(); Assert.Equal(2, children.Length);
            foreach (var item in children)
            {
                Assert.True(guids.Add(item.Guid));
                var person = world.GetDynamic<ImmutableDictionary<string, object?>>(item.Entity, "cmp.person", "property.person");
                Assert.Equal(item.SlotId == "a" ? 24 : 20, Assert.IsType<int>(person["age"]));
                Assert.Equal("worker", world.GetDynamic<string>(item.Entity, "cmp.person", "property.role"));
            }
        }
        var other = new EcsWorld(); doc.Package.Register(other);
        var again = doc.Package.Instantiate(other, "tpl.root");
        Assert.Equal(7, other.Count); Assert.Empty(result.Instances.Select(i => i.Guid).Intersect(again.Instances.Select(i => i.Guid)));
        Assert.Equal(before, doc.Source); Assert.False(doc.CanUndo);
    }
    private static int PreviewCount(XysEditDocument doc)
    {
        string source = doc.Source; var world = new EcsWorld(); doc.Package.Register(world);
        var result = doc.Package.Instantiate(world,"tpl.parent");
        Assert.Equal(world.Count,result.Instances.Count); Assert.Equal(source,doc.Source); return world.Count;
    }
}