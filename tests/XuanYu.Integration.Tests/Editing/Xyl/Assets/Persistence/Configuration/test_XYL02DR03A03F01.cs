using System.IO.Compression;
using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02DR03A03F01
{
    [Fact]
    public void OrdinaryZipAndJsonRemainOrdinaryAssets()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        string incoming = Directory.CreateDirectory(Path.Combine(temp.Root, "Incoming-F01")).FullName;
        string parent = resources.Project.RootPath;
        string zip = Path.Combine(incoming, "Ordinary.zip"), json = Path.Combine(incoming, "Ordinary.json");
        using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
        using (var writer = new StreamWriter(archive.CreateEntry("manifest.json").Open()))
            writer.Write("""{"format":"OtherProject","version":1}""");
        File.WriteAllText(json, """{"kind":"ordinary","value":1}""");
        foreach (string source in new[] { zip, json })
        {
            string target = resources.ImportFile(source, parent);
            Assert.Equal(Path.Combine(parent, Path.GetFileName(source)), target);
            Assert.Equal(File.ReadAllBytes(source), File.ReadAllBytes(target));
            Assert.NotNull(resources.ReadIdentity(target));
        }
    }

    [Fact]
    public void RecognizedUnsupportedZipIsNotSilentlyCopied()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        string incoming = Directory.CreateDirectory(Path.Combine(temp.Root, "Incoming-F01")).FullName;
        string zip = Path.Combine(incoming, "Unsupported.zip"), parent = resources.Project.RootPath;
        using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
        using (var writer = new StreamWriter(archive.CreateEntry("manifest.json").Open()))
            writer.Write("""{"format":"XYLabProject","version":99}""");
        Assert.Throws<InvalidDataException>(() => resources.ImportFile(zip, parent));
        Assert.False(File.Exists(Path.Combine(parent, "Unsupported.zip")));
        Assert.False(Directory.Exists(Path.Combine(parent, "Simulation", "Experiments", "Unsupported")));
    }
}