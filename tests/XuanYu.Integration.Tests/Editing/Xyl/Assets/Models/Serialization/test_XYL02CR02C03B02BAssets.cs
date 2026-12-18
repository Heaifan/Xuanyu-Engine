using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed partial class test_XYL02CR02C03B02BAssets
{
    private static XylMathModelDefinition Math(string expression = "x*2") => new("数学模型",
        [new("x", XylValue.FromNumber(3))], [new("y", expression)], ["y"], new Dictionary<string, Guid>());

    private static XylMathModelDefinition Call(Guid id) => Math("Double(x)") with
    { References = new Dictionary<string, Guid> { ["Double"] = id } };

    private static XylModelDefinition Basic() => new("旧基础",
        [new("x", XylValue.FromNumber(3))], [new("y", "x*2")]);

    private static XylCompositeDefinition Composite(Guid id)
    {
        Guid step = Guid.NewGuid();
        return new("旧复合", [new("x", XylValue.FromNumber(3))],
            [new(step, id, "引用", [new("x", new(null, "x"))])], [new("y", new(step, "y"))]);
    }

    [Fact]
    public void UnifiedAssetRoundTripUpdateAndCopy()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        string path = resources.CreateXylMathModel("Double", Math());
        var opened = resources.OpenXylModel(path);
        Assert.EndsWith(ProjectResources.XylModelExtension, path);
        Assert.Equal("Double", Assert.IsType<XylCompiledMathModel>(opened.Model).Definition.Name);
        Assert.Equal(6d, opened.Model.Evaluate()["y"].AsNumber());
        Assert.Single(resources.XylModelFiles());
        Assert.DoesNotContain("version", File.ReadAllText(path));
        Assert.Equal(path, resources.UpdateXylMathModel(opened.AssetId, Math("x*3")));
        Assert.Equal(opened.AssetId, resources.ReadIdentity(path));
        Assert.Equal("Double", XylMathModelJson.Deserialize(File.ReadAllText(path)).Name);
        string copy = resources.Copy(path, Path.GetDirectoryName(path)!, "Copy");
        var duplicate = resources.OpenXylModel(copy);
        Assert.NotEqual(opened.AssetId, duplicate.AssetId);
        Assert.Equal(9d, duplicate.Model.Evaluate()["y"].AsNumber());
        resources.UpdateXylMathModel(duplicate.AssetId, Math("x*4"));
        Assert.Equal(9d, resources.LoadXylModel(opened.AssetId).Evaluate()["y"].AsNumber());
        Assert.Equal(12d, resources.LoadXylModel(duplicate.AssetId).Evaluate()["y"].AsNumber());
    }

    [Fact]
    public void ReferenceSurvivesMoveRenameReloadAndProtectsSource()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        string source = resources.CreateXylMathModel("Double", Math()); Guid id = resources.ReadIdentity(source)!.Value;
        string caller = resources.CreateXylMathModel("Caller", Call(id)); Guid callerId = resources.ReadIdentity(caller)!.Value;
        string original = File.ReadAllText(caller);
        Assert.Contains(resources.InspectReferences().References, r => r.SourcePath == caller && r.TargetId == id);
        Assert.Throws<InvalidOperationException>(() => resources.Delete(source));
        string moved = resources.Move(source, resources.CreateDirectory(temp.Root, "Other"), "Renamed");
        Assert.Equal(id, resources.ReadIdentity(moved));
        Assert.Equal("Renamed", XylMathModelJson.Deserialize(File.ReadAllText(moved)).Name);
        Assert.Equal(6d, resources.LoadXylModel(id).Evaluate()["y"].AsNumber());
        context.Close(); context.Open(temp.Root); resources = context.Resources!;
        Assert.Equal(6d, resources.LoadXylModel(callerId).Evaluate()["y"].AsNumber());
        resources.UpdateXylMathModel(id, Math("x*3"));
        Assert.Equal("Renamed", XylMathModelJson.Deserialize(File.ReadAllText(moved)).Name);
        Assert.Equal(9d, resources.LoadXylModel(callerId).Evaluate()["y"].AsNumber());
        Assert.Equal(original, File.ReadAllText(caller));
        Assert.DoesNotContain(resources.InspectReferences().Issues, i => i.Path == caller);
    }

    [Fact]
    public void LegacyAndUnifiedAssetsCallEachOtherWithoutConversion()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        string basic = resources.CreateXylModel("Basic", Basic()); Guid basicId = resources.ReadIdentity(basic)!.Value;
        string composite = resources.CreateXylCompositeModel("Composite", Composite(basicId));
        Guid compositeId = resources.ReadIdentity(composite)!.Value;
        string basicSource = File.ReadAllText(basic), compositeSource = File.ReadAllText(composite);
        string unified = resources.CreateXylMathModel("Unified", Call(compositeId)); Guid unifiedId = resources.ReadIdentity(unified)!.Value;
        string outer = resources.CreateXylCompositeModel("Outer", Composite(unifiedId));
        Assert.Equal(6d, resources.OpenXylModel(outer).Model.Evaluate()["y"].AsNumber());
        Assert.Equal(6d, resources.CompileXylMathModel(Call(basicId)).Evaluate()["y"].AsNumber());
        Assert.IsType<XylCompiledModel>(resources.LoadXylModel(basicId));
        Assert.IsType<XylCompiledCompositeModel>(resources.LoadXylModel(compositeId));
        Assert.Equal(basicSource, File.ReadAllText(basic)); Assert.Equal(compositeSource, File.ReadAllText(composite));
    }
}