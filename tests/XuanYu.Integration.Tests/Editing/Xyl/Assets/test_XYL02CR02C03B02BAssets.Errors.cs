using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed partial class test_XYL02CR02C03B02BAssets
{
    [Fact]
    public void RejectsAssetCyclesAcrossFormatsWithoutWriting()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        string path = resources.CreateXylMathModel("A", Math()); Guid id = resources.ReadIdentity(path)!.Value;
        string nested = resources.CreateXylCompositeModel("B", Composite(id)); Guid nestedId = resources.ReadIdentity(nested)!.Value;
        string before = File.ReadAllText(path);
        Assert.Contains("循环引用", Assert.Throws<XylModelException>(() => resources.UpdateXylMathModel(id, Call(id))).Message);
        Assert.Contains("循环引用", Assert.Throws<XylModelException>(() => resources.UpdateXylMathModel(id, Call(nestedId))).Message);
        Assert.Equal(before, File.ReadAllText(path));
        File.WriteAllText(path, XylMathModelJson.Serialize(Call(nestedId)));
        Assert.Contains("循环引用", Assert.Throws<XylModelException>(() => resources.LoadXylModel(id)).Message);
    }

    [Fact]
    public void MissingAndWrongKindReferencesCannotBeSaved()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        string text = resources.CreateFile(temp.Root, "NotModel.txt"); Guid wrong = resources.ReadIdentity(text)!.Value;
        Assert.Throws<XylModelException>(() => resources.CreateXylMathModel("Missing", Call(Guid.NewGuid())));
        Assert.Throws<XylModelException>(() => resources.CreateXylMathModel("Wrong", Call(wrong)));
        Assert.Empty(resources.XylModelFiles());
        string path = resources.CreateXylMathModel("A", Math());
        File.WriteAllText(path, XylMathModelJson.Serialize(Call(wrong)));
        Assert.Contains(resources.InspectReferences().Issues, i => i.Path == path && i.Kind == ProjectReferenceIssueKind.WrongType);
        File.WriteAllText(path, XylMathModelJson.Serialize(Call(Guid.NewGuid())));
        Assert.Contains(resources.InspectReferences().Issues, i => i.Path == path && i.Kind == ProjectReferenceIssueKind.Missing);
    }

    [Fact]
    public void UnifiedReferencesRemainProjectLocal()
    {
        using var first = new TestAssetProject(); using var second = new TestAssetProject();
        var context = new ProjectContext(); context.Create(first.Root, "First"); var resources = context.Resources!;
        string path = resources.CreateXylMathModel("A", Math()); Guid id = resources.ReadIdentity(path)!.Value;
        context.Close(); context.Create(second.Root, "Second"); resources = context.Resources!;
        Assert.Throws<XylModelException>(() => resources.CreateXylMathModel("Cross", Call(id)));
        Assert.Throws<InvalidOperationException>(() => resources.UpdateXylMathModel(id, Math()));
        Assert.Empty(resources.XylModelFiles());
    }

    [Fact]
    public void InvalidUnifiedSourceIsReportedAndCannotBeOpened()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        string path = resources.CreateXylMathModel("A", Math()); Guid id = resources.ReadIdentity(path)!.Value;
        File.WriteAllText(path, """{"name":"A","inputs":{},"formulas":{},"outputs":["missing"]}""");
        Assert.Contains(resources.InspectReferences().Issues, i => i.Path == path && i.Kind == ProjectReferenceIssueKind.Read);
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => resources.LoadXylModel(id));
    }
}