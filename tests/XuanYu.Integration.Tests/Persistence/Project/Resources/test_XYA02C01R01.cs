using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02C01R01
{
    [Fact]
    public void OpenAutomaticallyRegistersExistingResourcesAndPreservesIdentity()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        var project = context.Create(temp.Root, "测试"); context.Close();
        string folder = Path.Combine(temp.Root, "Graphics", "Elements"); Directory.CreateDirectory(folder);
        string file = Path.Combine(folder, "Circle.svg"); File.WriteAllText(file, "<svg/>");
        string existing = Path.Combine(folder, "Old.svg"); File.WriteAllText(existing, "<svg/>");
        var oldId = Guid.NewGuid(); File.WriteAllText(existing + ".asset-id", oldId.ToString("D"));
        context.Open(temp.Root); var resources = context.Resources!;
        var id = resources.ReadIdentity(file);
        Assert.NotNull(id); Assert.NotEqual(Guid.Empty, id.Value);
        Assert.Equal(oldId, resources.ReadIdentity(existing));
        Assert.Empty(resources.IdentityIssues);
        Assert.False(File.Exists(project.ManifestPath + ".asset-id"));
        context.Close(); context.Open(temp.Root);
        Assert.Equal(id, context.Resources!.ReadIdentity(file));
        Assert.Equal("<svg/>", File.ReadAllText(file));
    }

    [Fact]
    public void RefreshRegistersNewFileAndHidesMetadataButCountsItsBytes()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        var project = context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string file = Path.Combine(temp.Root, "New.json"); File.WriteAllText(file, "{}");
        Assert.Null(resources.ReadIdentity(file));
        var root = resources.RefreshCatalog(); var id = resources.ReadIdentity(file);
        Assert.NotNull(id); Assert.Equal(2, root.FileCount);
        Assert.DoesNotContain(root.Descendants(), n => n.Kind == ProjectResourceKind.IdentityMetadata);
        Assert.Equal(new FileInfo(project.ManifestPath).Length + new FileInfo(file).Length +
            new FileInfo(file + ".asset-id").Length, root.Bytes);
        resources.RefreshCatalog(); Assert.Equal(id, resources.ReadIdentity(file));
    }

    [Fact]
    public void InvalidAndDuplicateIdentitiesAreReportedWithoutOverwriting()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string a = Path.Combine(temp.Root, "A.svg"), b = Path.Combine(temp.Root, "B.svg");
        string c = Path.Combine(temp.Root, "C.json");
        File.WriteAllText(a, "<svg/>"); File.WriteAllText(b, "<svg/>"); File.WriteAllText(c, "{}");
        string id = Guid.NewGuid().ToString("D");
        File.WriteAllText(a + ".asset-id", id); File.WriteAllText(b + ".asset-id", id);
        File.WriteAllText(c + ".asset-id", "invalid");
        var root = resources.RefreshCatalog();
        Assert.Equal(4, root.FileCount); Assert.Equal(2, resources.IdentityIssues.Count);
        Assert.Contains(resources.IdentityIssues, issue => issue.Contains("A.svg") && issue.Contains("B.svg"));
        Assert.Contains(resources.IdentityIssues, issue => issue.Contains("C.json"));
        Assert.Equal(id, File.ReadAllText(a + ".asset-id"));
        Assert.Equal(id, File.ReadAllText(b + ".asset-id"));
        Assert.Equal("invalid", File.ReadAllText(c + ".asset-id"));
    }
}