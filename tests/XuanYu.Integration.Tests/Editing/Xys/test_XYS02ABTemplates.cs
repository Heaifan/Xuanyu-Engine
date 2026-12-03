using Xunit;
using System.Numerics;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;
using XuanYu.World.Ecs;

namespace XuanYu.Integration.Tests;

public sealed class test_XYS02ABTemplates
{
    private const string Source = """
        {"format":"XYS","version":"0.2.0","types":[],"properties":[{"id":"property.n","name":"N","type":"Float64","default":1},{"id":"property.on","name":"On","type":"Bool","default":true}],"components":[{"id":"cmp.data","name":"数据","properties":[{"ref":"property.n"}]},{"id":"cmp.extra","name":"附加","properties":[{"ref":"property.on"}]}],"templates":[{"id":"tpl.a","name":"对象","components":[{"ref":"cmp.data","values":{"property.n":2}}]},{"id":"tpl.b","name":"组合","components":[],"members":[{"id":"a","name":"成员","template":"tpl.a"},{"id":"a2","name":"成员","template":"tpl.a"},{"id":"a3","name":"成员","template":"tpl.a"}]},{"id":"tpl.c","name":"上级","components":[],"members":[{"id":"b","name":"成员组","template":"tpl.b"},{"id":"b2","name":"成员组","template":"tpl.b"}]}]}
        """;
    private static XysEditDocument Open() { var doc = new XysEditDocument(); doc.Open(Source); return doc; }
    private static JsonObject Template(JsonObject root, string id) => XysResourceEdits.Resource(root,"templates",id);
    private static JsonObject Member(JsonObject root) => XysResourceEdits.Find(Template(root,"tpl.b")["members"]!.AsArray(),"a");
    [Fact]
    public void TemplateMountOverrideAndResetUseActualEcs()
    {
        var doc = Open();
        doc.Edit(root => { var a = Template(root,"tpl.a"); XysTemplateEdits.Attach(a,"cmp.extra"); XysTemplateEdits.SetValue(a,"cmp.data","property.n",JsonValue.Create(9),false); });
        var world = new EcsWorld(); doc.Package.Register(world); var id = doc.Package.InstantiateBase(world,"tpl.a");
        Assert.Equal(9d,world.GetDynamic<double>(id,"cmp.data","property.n")); Assert.True(world.GetDynamic<bool>(id,"cmp.extra","property.on"));
        doc.Edit(root => XysTemplateEdits.SetValue(Template(root,"tpl.a"),"cmp.data","property.n",null,true));
        world = new EcsWorld(); doc.Package.Register(world); id = doc.Package.InstantiateBase(world,"tpl.a");
        Assert.Equal(1d,world.GetDynamic<double>(id,"cmp.data","property.n")); Assert.True(doc.Undo());
        Assert.Equal(9d,Assert.IsType<double>(doc.Package.Templates["tpl.a"].Components[0].Values["property.n"]));
    }
    [Fact]
    public void MembersCompileIndependentOverridesAndRecursiveCounts()
    {
        var doc = Open(); Assert.Equal(new BigInteger(9),doc.Package.Templates["tpl.c"].EntityCount);
        doc.Edit(root => { var member = Member(root); XysTemplateEdits.SetMemberValue(member,"cmp.data","property.n",JsonValue.Create(7),false);
            XysTemplateEdits.ChangeMemberComponent(member,"cmp.extra",false,true); });
        var members = doc.Package.Templates["tpl.b"].Members; Assert.Equal(3,members.Count);
        var slot = Assert.Single(members,m => m.Id == "a");
        Assert.Equal(7d,Assert.IsType<double>(slot.Components[0].Values["property.n"]));
        Assert.Equal(2d,Assert.IsType<double>(doc.Package.Templates["tpl.a"].Components[0].Values["property.n"]));
        Assert.Equal(2d,Assert.IsType<double>(members[1].Components[0].Values["property.n"])); Assert.Equal(2,slot.Components.Count);
        doc.Edit(root => XysTemplateEdits.ChangeMemberComponent(Member(root),"cmp.data",true,false));
        Assert.Equal("cmp.extra",Assert.Single(doc.Package.Templates["tpl.b"].Members.Single(m=>m.Id=="a").Components).Component.Schema.Id);
        doc.Edit(root => XysTemplateEdits.ChangeMemberComponent(Member(root),"cmp.data",true,true));
        var restored = doc.Package.Templates["tpl.b"].Members.Single(m=>m.Id=="a").Components.Single(c=>c.Component.Schema.Id=="cmp.data");
        Assert.Equal(2d,Assert.IsType<double>(restored.Values["property.n"]));
    }
    [Fact]
    public void CyclesAndInvalidMemberOverridesDoNotCommit()
    {
        var doc = Open(); var old = doc.Package;
        Assert.Throws<InvalidDataException>(() => doc.Edit(root => XysV2Edits.AddMembers(Template(root,"tpl.a"),"tpl.c","循环",1)));
        Assert.Throws<InvalidDataException>(() => doc.Edit(root => XysTemplateEdits.SetMemberValue(Member(root),"cmp.extra","property.on",JsonValue.Create(false),false)));
        Assert.Same(old,doc.Package); Assert.False(doc.CanUndo);
    }
    [Fact]
    public void RepresentationRoundTripsAndRejectsInvalidSize()
    {
        var doc = Open(); var guid = Guid.NewGuid();
        doc.Edit(root => Template(root,"tpl.a")["representation"] = new JsonObject { ["asset"] = guid.ToString("D"), ["sizeMode"] = "meters", ["size"] = 4 });
        var loaded = new XysEditDocument(); loaded.Open(doc.Source); Assert.Equal(guid,loaded.Package.Templates["tpl.a"].Representation!.Asset);
        Assert.Equal(4d,loaded.Package.Templates["tpl.a"].Representation!.Size);
        Assert.Throws<InvalidDataException>(() => doc.Edit(root => Template(root,"tpl.a")["representation"]!["size"] = -1));
        Assert.Null(doc.Package.Templates["tpl.b"].Representation);
    }
    [Fact]
    public void SourceLocationUsesRefForMountsAndIdForMembers()
    {
        var component = XysSourceIndex.Find(Source,"templates","tpl.a","cmp.data","components")!.Value;
        Assert.Equal("\"ref\":\"cmp.data\"",Source.Substring(component.Start,component.Length));
        var member = XysSourceIndex.Find(Source,"templates","tpl.b","a","members")!.Value;
        Assert.Equal("\"id\":\"a\"",Source.Substring(member.Start,member.Length));
    }
}