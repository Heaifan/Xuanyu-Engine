using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYAFMTR02
{
    [XyaCaseSensitiveFileSystemFact]
    public void UppercaseIdentityMovesWithLegacyModelAndPreservesComposite()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        string basic = resources.CreateXylModel("Basic", new("计算",
            [new("x", XylValue.FromNumber(3))], [new("y", "x*2")]));
        Guid basicId = resources.ReadIdentity(basic)!.Value, step = Guid.NewGuid();
        string composite = resources.CreateXylCompositeModel("Composite", new("组合",
            [new("x", XylValue.FromNumber(4))],
            [new(step, basicId, "引用", [new("x", new(null, "x"))])], [new("y", new(step, "y"))]));
        Guid compositeId = resources.ReadIdentity(composite)!.Value;
        double output = resources.LoadXylModel(compositeId).Evaluate()["y"].AsNumber();
        context.Close();
        string legacy = Path.ChangeExtension(basic, ".xylmodel");
        byte[] bytes = File.ReadAllBytes(basic), identity = File.ReadAllBytes(basic + ".asset-id");
        File.Move(basic, legacy); File.Move(basic + ".asset-id", legacy + ".ASSET-ID");

        Assert.Equal(1, context.MigrateClosedProject(temp.Root));
        context.Open(temp.Root);
        Assert.Equal(basicId, context.Resources!.ReadIdentity(basic));
        Assert.Equal(output, context.Resources.LoadXylModel(compositeId).Evaluate()["y"].AsNumber());
        context.Close();
        Assert.False(File.Exists(legacy)); Assert.False(File.Exists(legacy + ".ASSET-ID"));
        Assert.Equal(bytes, File.ReadAllBytes(basic)); Assert.Equal(identity, File.ReadAllBytes(basic + ".asset-id"));
        Assert.Equal(0, context.MigrateClosedProject(temp.Root));
    }

    [XyaCaseSensitiveFileSystemTheory]
    [InlineData("project.XYPRJ", 0)]
    [InlineData("project.XYPROJECT", 1)]
    public void UppercaseManifestIsRecognizedOpenedAndMigrated(string name, int moveCount)
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        var project = context.Create(temp.Root, "Project"); context.Close();
        string canonical = project.ManifestPath, actual = Path.Combine(temp.Root, name);
        byte[] bytes = File.ReadAllBytes(canonical);
        File.Move(canonical, actual);

        Assert.Equal(ProjectResourceKind.ProjectManifest, ProjectResourceTypes.Classify(name, false));
        Assert.False(RecentProjects.IsMissing(temp.Root));
        Assert.Equal(project.Manifest.Id, context.Open(temp.Root).Manifest.Id);
        Assert.Equal(actual, context.Current!.ManifestPath);
        context.Close();
        Assert.Equal(moveCount, context.MigrateClosedProject(temp.Root));
        Assert.Equal(0, context.MigrateClosedProject(temp.Root));
        Assert.Equal(bytes, File.ReadAllBytes(moveCount == 0 ? actual : canonical));
    }

    [XyaCaseSensitiveFileSystemTheory]
    [InlineData("duplicate")]
    [InlineData("target")]
    public void CaseVariantIdentityConflictStopsMigrationWithoutChangingFiles(string scenario) =>
        CheckIdentityConflict(scenario, ".ASSET-ID");

    [Theory]
    [InlineData("invalid")]
    [InlineData("target")]
    public void InvalidOrOccupiedIdentityStopsMigrationWithoutChangingFiles(string scenario) =>
        CheckIdentityConflict(scenario, ".asset-id");

    private static void CheckIdentityConflict(string scenario, string suffix)
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); context.Close();
        string source = Path.Combine(temp.Root, "Basic.xylmodel"), target = Path.ChangeExtension(source, ".xymdl");
        File.WriteAllText(source, "模型");
        File.WriteAllText(source + suffix, scenario == "invalid" ? "bad" : Guid.NewGuid().ToString("D"));
        if (scenario == "duplicate") File.WriteAllText(source + ".asset-id", Guid.NewGuid().ToString("D"));
        if (scenario == "target") File.WriteAllText(target + suffix, Guid.NewGuid().ToString("D"));
        var before = Directory.GetFiles(temp.Root).Order().Select(p => (p, File.ReadAllText(p))).ToArray();

        if (scenario == "invalid") Assert.Throws<InvalidDataException>(() => context.MigrateClosedProject(temp.Root));
        else Assert.Throws<IOException>(() => context.MigrateClosedProject(temp.Root));
        Assert.Equal(before, Directory.GetFiles(temp.Root).Order().Select(p => (p, File.ReadAllText(p))).ToArray());
    }
}
