using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed partial class test_XYL02CR01CModelAssets
{
    [Fact]
    public void ReferenceReportAndDeletionUseModelGuid()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        string basic = resources.CreateXylModel("Basic", Basic()); Guid id = resources.ReadIdentity(basic)!.Value;
        string inner = resources.CreateXylCompositeModel("Inner", Composite(id));
        var report = resources.InspectReferences();
        Assert.Contains(report.References, r => r.SourcePath == inner && r.TargetPath == basic && r.TargetId == id);
        Assert.DoesNotContain(report.Issues, i => i.Path == inner);
        Assert.Throws<InvalidOperationException>(() => resources.Delete(basic)); Assert.True(File.Exists(basic));
        resources.DeleteMany([basic, inner]);
        Assert.False(File.Exists(basic)); Assert.False(File.Exists(inner));
    }

    [Fact]
    public void RejectsSelfAndIndirectCycleWithoutChangingExistingAsset()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        string basic = resources.CreateXylModel("Basic", Basic()); Guid id = resources.ReadIdentity(basic)!.Value;
        string inner = resources.CreateXylCompositeModel("Inner", Composite(id)); Guid innerId = resources.ReadIdentity(inner)!.Value;
        string outer = resources.CreateXylCompositeModel("Outer", Composite(innerId)); Guid outerId = resources.ReadIdentity(outer)!.Value;
        string original = File.ReadAllText(inner);
        Assert.Contains("循环引用", Assert.Throws<XylModelException>(() => resources.UpdateXylCompositeModel(innerId, Composite(innerId))).Message);
        Assert.Contains("循环引用", Assert.Throws<XylModelException>(() => resources.UpdateXylCompositeModel(innerId, Composite(outerId))).Message);
        Assert.Equal(original, File.ReadAllText(inner));
        File.WriteAllText(inner, XylCompositeJson.Serialize(Composite(outerId)));
        Assert.Contains("循环引用", Assert.Throws<XylModelException>(() => resources.LoadXylModel(outerId)).Message);
    }

    [Fact]
    public void MissingAndWrongKindReferencesAreRejectedBeforeSaving()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        string text = resources.CreateFile(temp.Root, "NotModel.txt"); Guid wrong = resources.ReadIdentity(text)!.Value;
        Assert.Throws<XylModelException>(() => resources.CreateXylCompositeModel("Missing", Composite(Guid.NewGuid())));
        Assert.Throws<XylModelException>(() => resources.CreateXylCompositeModel("Wrong", Composite(wrong)));
        Assert.Empty(resources.XylModelFiles());
        string basic = resources.CreateXylModel("Basic", Basic()); Guid id = resources.ReadIdentity(basic)!.Value;
        string inner = resources.CreateXylCompositeModel("Inner", Composite(id));
        File.WriteAllText(inner, XylCompositeJson.Serialize(Composite(wrong)));
        Assert.Contains(resources.InspectReferences().Issues, i => i.Path == inner && i.Kind == ProjectReferenceIssueKind.WrongType);
        Guid missing = Guid.NewGuid(); File.WriteAllText(inner, XylCompositeJson.Serialize(Composite(missing)));
        Assert.Contains(resources.InspectReferences().Issues, i => i.Path == inner && i.Kind == ProjectReferenceIssueKind.Missing);
    }

    [Fact]
    public void ModelsCannotResolveAcrossProjects()
    {
        using var first = new TestAssetProject(); using var second = new TestAssetProject();
        var context = new ProjectContext(); context.Create(first.Root, "First"); var resources = context.Resources!;
        string basic = resources.CreateXylModel("Basic", Basic()); Guid id = resources.ReadIdentity(basic)!.Value;
        context.Close(); context.Create(second.Root, "Second"); resources = context.Resources!;
        Assert.Empty(resources.XylModelFiles());
        Assert.Throws<XylModelException>(() => resources.LoadXylModel(id));
        Assert.Throws<ArgumentException>(() => resources.OpenXylModel(basic));
        Assert.Throws<InvalidOperationException>(() => resources.UpdateXylModel(id, Basic()));
    }
}