using System.Text.Json.Nodes;
using Xunit;
using XuanYu.Editor.Xys;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;

namespace XuanYu.Integration.Tests;

public sealed class test_XYSV2Editor
{
    private const string Source = """
        {"format":"XYS","version":"0.2.0","types":[],"properties":[
         {"id":"property.name","name":"姓名","type":"String","default":"未命名"},
         {"id":"property.age","name":"年龄","type":"Int32","default":18}],
         "components":[{"id":"cmp.identity","name":"身份属性","properties":[{"ref":"property.name"},{"ref":"property.age","default":20}]}],
         "templates":[{"id":"tpl.person","name":"步枪兵","components":[{"ref":"cmp.identity","values":{"property.age":22}}]},
         {"id":"tpl.group","name":"步枪兵组","components":[]}]}
        """;
    private static XysEditDocument Open() { var doc = new XysEditDocument(); doc.Open(Source); return doc; }
    private static JsonObject Resource(JsonObject root, string section, string id) => XysResourceEdits.Resource(root, section, id);
    [Fact]
    public void BatchMembers_AreIndependentAndSurviveReordering()
    {
        var doc = Open();
        doc.Edit(root => XysV2Edits.AddMembers(Resource(root,"templates","tpl.group"), "tpl.person", "步枪兵", 5));
        var original = doc.Package.Templates["tpl.group"].Members.Select(m => m.Id).ToArray();
        Assert.Equal(5, original.Distinct().Count());
        doc.Edit(root =>
        {
            var list = Resource(root,"templates","tpl.group")["members"]!.AsArray();
            XysTemplateEdits.SetMemberValue(XysResourceEdits.Find(list, original[1]), "cmp.identity", "property.name", JsonValue.Create("卡尔"), false);
            XysResourceEdits.Move(list, original[1], -1);
        });
        var world = new EcsWorld(); doc.Package.Register(world); var instances = doc.Package.Instantiate(world, "tpl.group");
        Assert.Equal(6, world.Count); Assert.Equal(6, instances.Instances.Select(i => i.Guid).Distinct().Count());
        var selected = Assert.Single(instances.Instances, i => i.SlotId == original[1]);
        Assert.Equal("卡尔", world.GetDynamic<string>(selected.Entity,"cmp.identity","property.name"));
        Assert.All(instances.Instances.Where(i => i.Parent.HasValue && i.SlotId != original[1]), i =>
            Assert.Equal("未命名", world.GetDynamic<string>(i.Entity,"cmp.identity","property.name")));
        Assert.Equal(22, world.GetDynamic<int>(selected.Entity,"cmp.identity","property.age"));
        Assert.True(doc.Undo()); Assert.True(doc.Redo());
        Assert.Equal(original[1], doc.Package.Templates["tpl.group"].Members[0].Id);
    }
    [Fact]
    public void GuiEditsAndSourceChanges_ShareDocumentAndInheritance()
    {
        var doc = Open();
        doc.Edit(root => XysV2Edits.SetPropertyDefault(Resource(root,"components","cmp.identity"), "property.age", JsonValue.Create(25), false));
        Assert.Equal(25, Assert.IsType<int>(doc.Package.Components["cmp.identity"].Fields["property.age"].DefaultValue));
        doc.Edit(root => XysTemplateEdits.SetValue(Resource(root,"templates","tpl.person"), "cmp.identity", "property.age", null, true));
        var world = new EcsWorld(); doc.Package.Register(world); var id = doc.Package.InstantiateBase(world,"tpl.person");
        Assert.Equal(25, world.GetDynamic<int>(id,"cmp.identity","property.age"));
        Assert.Throws<InvalidDataException>(() => doc.ApplySource(doc.Source.Replace("property.name", "property.missing", StringComparison.Ordinal).Replace("\"id\": \"property.missing\"", "\"id\": \"property.name\"", StringComparison.Ordinal)));
        Assert.True(doc.Undo());
        Assert.Equal(22, Assert.IsType<int>(doc.Package.Templates["tpl.person"].Components[0].Values["property.age"]));
        var loc = XysSourceIndex.Find(doc.Source,"components","cmp.identity","property.age","properties"); Assert.NotNull(loc);
        Assert.Contains("property.age", doc.Source.Substring(loc!.Value.Start, loc.Value.Length));
    }
    [Fact]
    public void ImportPreview_UsesVersionAndPreservesOtherResources()
    {
        var doc = Open();
        var preview = doc.PrepareImport("""{"format":"XYS","version":"0.2.0","properties":[{"id":"property.age","default":19}]}""", XysImportMode.Merge);
        Assert.Contains(preview.Changes, c => c.Contains("properties/property.age", StringComparison.Ordinal));
        Assert.True(doc.ApplyImport(preview)); Assert.Equal(19, Assert.IsType<int>(doc.Package.Properties["property.age"].DefaultValue));
        Assert.Equal(2, doc.Package.Templates.Count);
        const string legacy = """{"format":"XYS","version":"0.1.0","types":[],"components":[],"relationTypes":[],"templates":[]}""";
        var before = doc.Package;
        Assert.Throws<InvalidDataException>(() => doc.PrepareImport(legacy, XysImportMode.Merge));
        Assert.Throws<InvalidDataException>(() => doc.ApplySource(legacy));
        Assert.Throws<InvalidDataException>(() => doc.Open(legacy));
        Assert.Same(before, doc.Package);
        Assert.True(doc.Undo()); Assert.True(doc.Redo());
    }
    [Fact]
    public void MemberResetAndDelete_PreserveOtherIds()
    {
        var doc = Open();
        doc.Edit(r => XysV2Edits.AddMembers(Resource(r,"templates","tpl.group"),"tpl.person","成员",2));
        var ids = doc.Package.Templates["tpl.group"].Members.Select(m => m.Id).ToArray();
        doc.Edit(r => XysTemplateEdits.SetMemberValue(XysResourceEdits.Find(Resource(r,"templates","tpl.group")["members"]!.AsArray(),ids[0]),"cmp.identity","property.age",JsonValue.Create(27),false));
        doc.Edit(r => XysTemplateEdits.SetMemberValue(XysResourceEdits.Find(Resource(r,"templates","tpl.group")["members"]!.AsArray(),ids[0]),"cmp.identity","property.age",null,true));
        var world = new EcsWorld(); doc.Package.Register(world); var result = doc.Package.Instantiate(world,"tpl.group");
        Assert.Equal(22,world.GetDynamic<int>(result.Instances[1].Entity,"cmp.identity","property.age"));
        doc.Edit(r => XysResourceEdits.Remove(Resource(r,"templates","tpl.group")["members"]!.AsArray(),ids[0]));
        Assert.Equal(ids[1],Assert.Single(doc.Package.Templates["tpl.group"].Members).Id);
        Assert.True(doc.Undo()); Assert.Equal(2,doc.Package.Templates["tpl.group"].Members.Count);
    }
    [Fact]
    public void CompositionCycle_IsRejectedWithoutCommitting()
    {
        var doc = Open(); var before = doc.Package;
        Assert.Throws<InvalidDataException>(() => doc.Edit(root => XysV2Edits.AddMembers(Resource(root,"templates","tpl.group"), "tpl.group", "循环", 1)));
        Assert.Same(before, doc.Package); Assert.False(doc.CanUndo);
    }
}