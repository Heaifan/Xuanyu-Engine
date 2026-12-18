using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using XuanYu.World;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR02S03B04C
{
    private const string Source = """
        {"format":"XYS","version":"0.2.0","types":[],"properties":[
        {"id":"property.amount","name":"数值","type":"Float64","default":10},
        {"id":"property.flag","name":"开关","type":"Bool","default":true},
        {"id":"property.large","name":"长整数","type":"Int64","default":"9007199254740993"}],
        "components":[{"id":"cmp.data","name":"数据","properties":[
        {"ref":"property.amount"},{"ref":"property.flag"},{"ref":"property.large"}]}],
        "templates":[{"id":"tpl.item","name":"实体","components":[{"ref":"cmp.data"}]}]}
        """;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ProjectAssetRoundTripAndIsolatedPreview(bool traced)
    {
        using var temp = new TestAssetProject(); var project = new ProjectContext();
        project.Create(temp.Root, "Project"); var resources = project.Resources!;
        string packagePath = AddPackage(resources, "entities.json");
        var package = resources.ReadEntityPackage(packagePath);
        var world = new WorldScene();
        Guid entity = Assert.Single(world.DeployXys(package, "tpl.item", default).Instances).Guid;
        string modelPath = resources.CreateXylMathModel("Growth", XylMathModelJson.Deserialize("""
            {"name":"增长","inputs":{"x":0},"formulas":{"y":"x+3"},"outputs":["y"]}
            """));
        var registry = resources.CreateXyrWorkflowRegistry();
        var model = registry.Get($"xyl.model:{resources.ReadIdentity(modelPath)!.Value:D}");
        var draft = new XyrWorkflowDraft { Registry = registry };
        draft.Load([Field("xys.read", entity, "property.amount", "name", "x")]);
        Assert.Equal("x", draft.InsertWithMatchingInputs(XyrWorkflowSlot.Root(1), model, registry).Arguments["in.x"]);
        draft.Load([.. draft.Steps, Field("xys.write", entity, "property.amount", "value", "y"),
            Field("xys.read", entity, "property.amount", "name", "after"),
            new("output", new Dictionary<string, string> { ["name"] = "result", ["value"] = "after" })]);
        string path = resources.CreateXyrWorkflow("Rule", draft.Steps);
        var opened = resources.OpenXyrWorkflow(path);
        draft.Load(opened.Steps); draft.ApplySource(XyrWorkflowJson.Serialize(draft.Steps, registry));
        Assert.Equal(path, resources.UpdateXyrWorkflow(opened.AssetId, draft.Steps));
        XyrWorkflowExecutionMode mode = default;
        var result = XyrWorkflowPreview.Run(draft, registry, traced ? new XyrWorkflowTrace() : null,
            value => mode = value, null, world);
        Assert.Equal(traced ? XyrWorkflowExecutionMode.Traced : XyrWorkflowExecutionMode.Compiled, mode);
        Assert.Equal(13d, result.Result.Outputs["result"].AsNumber());
        Assert.Equal(10d, world.GetXysValue<double>(entity, "cmp.data", "property.amount"));
    }

    [Fact]
    public void CatalogUsesActualSchemaAndRejectsAmbiguousComponents()
    {
        using var temp = new TestAssetProject(); var project = new ProjectContext();
        project.Create(temp.Root, "Project"); var resources = project.Resources!;
        AddPackage(resources, "one.json"); var registry = resources.CreateXyrWorkflowRegistry();
        var fields = registry.Get("xys.read").XysComponents!["cmp.data"].Fields;
        Assert.True(XyrXysValueBinding.IsSupported(fields["property.amount"]));
        Assert.True(XyrXysValueBinding.IsSupported(fields["property.flag"]));
        Assert.False(XyrXysValueBinding.IsSupported(fields["property.large"]));
        var world = new WorldScene();
        Guid entity = Assert.Single(world.DeployXys(XysPackage.Parse(Source), "tpl.item", default).Instances).Guid;
        var catalog = registry.Get("xys.read").XysComponents!;
        var component = Assert.Single(XyrXysFieldSelection.Components(world, entity, catalog));
        Assert.Equal(new[] { "property.amount", "property.flag" },
            XyrXysFieldSelection.Fields(component, catalog).Select(f => f.Id));
        Assert.Throws<NotSupportedException>(() => resources.CreateXyrWorkflow("Invalid",
            [Field("xys.read", Guid.NewGuid(), "property.large", "name", "x")]));
        AddPackage(resources, "two.json"); var messages = new List<string>();
        var duplicate = resources.CreateXyrWorkflowRegistry(messages.Add);
        Assert.DoesNotContain(duplicate.Instructions, i => i.Id == "xys.read");
        Assert.Contains(messages, m => m.Contains("cmp.data", StringComparison.Ordinal));
        Assert.Throws<ArgumentException>(() => resources.CreateXyrWorkflow("Ambiguous",
            [Field("xys.read", Guid.NewGuid(), "property.amount", "name", "x")]));
    }

    private static string AddPackage(ProjectResources resources, string name)
    {
        string directory = Path.Combine(resources.Project.RootPath, "Entities"); Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, name); File.WriteAllText(path, Source);
        resources.Register(path); return path;
    }

    private static XyrWorkflowStep Field(string id, Guid entity, string field, string key, string value) =>
        new(id, new Dictionary<string, string> { ["entity"] = entity.ToString("D"),
            ["component"] = "cmp.data", ["field"] = field, [key] = value });
}