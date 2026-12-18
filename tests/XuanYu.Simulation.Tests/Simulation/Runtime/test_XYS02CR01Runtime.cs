using Xunit;
using XuanYu.Runtime;
using XuanYu.World;
using XuanYu.World.Xys;

namespace XuanYu.World.Tests;

public sealed class test_XYS02CR01Runtime
{
    private const string Source = """
        {"format":"XYS","version":"0.2.0","types":[],"properties":[
        {"id":"property.n","name":"数值","type":"Int32","default":1},
        {"id":"property.text","name":"文本","type":"String","default":"初始"},
        {"id":"property.flag","name":"开关","type":"Bool","default":true}],
        "components":[{"id":"cmp.data","name":"数据","properties":[{"ref":"property.n"},{"ref":"property.text"}]},
        {"id":"cmp.flag","name":"开关","properties":[{"ref":"property.flag"}]}],
        "templates":[{"id":"tpl.item","name":"成员","components":[{"ref":"cmp.data"}]},
        {"id":"tpl.group","name":"组合","components":[],"members":[
        {"id":"a","name":"甲","template":"tpl.item","overrides":{"addComponents":[{"ref":"cmp.flag"}],"values":{"cmp.data":{"property.n":7}}}},
        {"id":"b","name":"乙","template":"tpl.item"}]}]}
        """;

    [Fact]
    public void RuntimeQueriesMatchActualComponentsAndReturnStableGuids()
    {
        var editor = new WorldScene();
        var ids = editor.DeployXys(XysPackage.Parse(Source), "tpl.group", default).Instances;
        Guid root = ids[0].Guid, a = ids[1].Guid, b = ids[2].Guid;
        var session = new SimulationSession(editor); session.Start();
        var runtime = Assert.IsType<WorldScene>(session.RunningWorld);
        Assert.Equal(3, runtime.QueryXysEntities().Count);
        Assert.Equal(new[] { a, b }.OrderBy(id => id), runtime.QueryXysEntities("cmp.data").OrderBy(id => id));
        Assert.Equal(a, Assert.Single(runtime.QueryXysEntities("cmp.data", "cmp.flag")));
        Assert.False(runtime.HasXysComponent(root, "cmp.data"));
        Assert.True(runtime.HasXysComponent(a, "cmp.flag"));
        Assert.False(runtime.HasXysComponent(b, "cmp.flag"));
        Assert.Equal(root, runtime.GetOrganizationParent(a));
        Assert.Throws<KeyNotFoundException>(() => runtime.QueryXysEntities("cmp.missing"));
        var snapshot = runtime.QueryXysEntities("cmp.data");
        Assert.True(runtime.Delete(a));
        Assert.Equal(b, Assert.Single(runtime.QueryXysEntities("cmp.data")));
        Assert.Empty(runtime.QueryXysEntities("cmp.flag"));
        Assert.Contains(a, snapshot);
        Assert.Equal(2, editor.QueryXysEntities("cmp.data").Count);
        session.Stop();
    }

    [Fact]
    public void RuntimeWritesAreIndependentAndRestartUsesCurrentEditorValues()
    {
        var editor = new WorldScene(); var package = XysPackage.Parse(Source);
        string original = package.ToJson();
        var ids = editor.DeployXys(package, "tpl.group", default).Instances;
        Guid root = ids[0].Guid, a = ids[1].Guid, b = ids[2].Guid;
        editor.SetXysValue(a, "cmp.data", "property.n", 12);
        var session = new SimulationSession(editor); session.Start();
        var runtime = Assert.IsType<WorldScene>(session.RunningWorld);
        Assert.Equal(12, runtime.GetXysValue<int>(a, "cmp.data", "property.n"));
        var component = runtime.GetXysComponents(a).Single(c => c.Schema.Id == "cmp.data");
        var field = component.Fields["property.n"];
        runtime.WriteXysField(a, component, field, 99);
        Assert.Equal(99, Assert.IsType<int>(runtime.ReadXysField(a, component, field)));
        runtime.SetXysValue(a, "cmp.data", "property.text", "运行中");
        Assert.Equal(1, runtime.GetXysValue<int>(b, "cmp.data", "property.n"));
        Assert.Equal(12, editor.GetXysValue<int>(a, "cmp.data", "property.n"));
        Assert.Equal("初始", editor.GetXysValue<string>(a, "cmp.data", "property.text"));
        editor.SetXysValue(a, "cmp.data", "property.n", 42);
        Assert.Equal(99, runtime.GetXysValue<int>(a, "cmp.data", "property.n"));
        Assert.True(runtime.SetOrganizationParent(a, b));
        Assert.Equal(root, editor.GetOrganizationParent(a));
        Assert.Equal(b, runtime.GetOrganizationParent(a));
        for (int i = 0; i < 30; i++) session.Step();
        Assert.Equal(30L, session.TickCount); Assert.Equal(1d, session.ElapsedSeconds);
        session.Stop(); Assert.Null(session.RunningWorld);
        session.Start(); var next = Assert.IsType<WorldScene>(session.RunningWorld);
        Assert.NotSame(runtime, next); Assert.Equal(0L, session.TickCount);
        Assert.Equal(42, next.GetXysValue<int>(a, "cmp.data", "property.n"));
        Assert.Equal("初始", next.GetXysValue<string>(a, "cmp.data", "property.text"));
        Assert.Equal(root, next.GetOrganizationParent(a));
        Assert.Equal(original, package.ToJson());
        session.Stop();
    }
}