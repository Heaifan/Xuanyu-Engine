using System.Xml.Linq;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02D02BPreview
{
    [Fact]
    public void ImportedNestedCompositePreviewUsesCurrentProjectAndRetainsSource()
    {
        using var old = new TestAssetProject(); using var target = new TestAssetProject();
        var legacy = VectorAssetLibrary.ForProject(old.Root); legacy.EnsureTypedRoots();
        var shape = new XyvDocument();
        shape.ApplySource("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect x='10' y='10' width='30' height='30' fill='red'/></svg>");
        string part = legacy.SaveTyped("", "Part", shape);
        Guid partId = legacy.GetOrCreateId(part);
        var first = XyvDocument.CreateSymbol(SymbolDocumentKind.Composite);
        first.AddReference(legacy, partId);
        string firstPath = legacy.SaveTyped("", "First", first);
        var second = XyvDocument.CreateSymbol(SymbolDocumentKind.Composite);
        second.AddReference(legacy, legacy.GetOrCreateId(firstPath));
        string secondPath = legacy.SaveTyped("", "Second", second);
        Guid secondId = legacy.GetOrCreateId(secondPath);
        var context = new ProjectContext(); context.Create(target.Root, "Target");
        var resources = context.Resources!;
        Assert.Equal(3, resources.AppendStarterResources(legacy.DirectoryPath));
        string imported = resources.Graphics.Find(secondId)!;
        byte[] before = File.ReadAllBytes(imported);
        XNamespace ns = "http://www.w3.org/2000/svg";
        Assert.Empty(XElement.Load(imported).Descendants(ns + "rect"));
        var preview = resources.ReadVectorPreview(imported);
        Assert.Contains(preview.Descendants(ns + "rect"), r => (string?)r.Attribute("fill") == "red");
        string copiedPart = resources.Graphics.Find(partId)!;
        string renamed = resources.Rename(copiedPart, "Renamed.svg");
        Assert.Equal(partId, resources.Graphics.GetOrCreateId(renamed));
        shape.ApplySource(shape.Svg.Replace("red", "blue", StringComparison.Ordinal));
        resources.Graphics.Update(renamed, shape);
        Assert.Contains(resources.ReadVectorPreview(imported).Descendants(ns + "rect"), r => (string?)r.Attribute("fill") == "blue");
        Assert.Equal(before, File.ReadAllBytes(imported));
        Assert.Contains("red", File.ReadAllText(part));
        Assert.Equal(0, resources.AppendStarterResources(legacy.DirectoryPath));
    }

    [Fact]
    public void SwitchingProjectUsesOnlyItsOwnGraphicsDirectory()
    {
        using var first = new TestAssetProject(); using var second = new TestAssetProject();
        var context = new ProjectContext(); context.Create(first.Root, "First");
        var library = context.Resources!.Graphics; library.EnsureTypedRoots();
        var shape = new XyvDocument(); shape.AddRectangle(40, 40, 20, 10);
        string path = library.SaveTyped("", "Part", shape);
        Guid id = library.GetOrCreateId(path);
        context.Close(); context.Create(second.Root, "Second");
        var resources = context.Resources!;
        Assert.Equal(Path.Combine(second.Root, "Graphics"), resources.Graphics.DirectoryPath);
        Assert.Null(resources.Graphics.Find(id));
        Assert.False(resources.Graphics.Contains(path));
        Assert.ThrowsAny<ArgumentException>(() => resources.ReadVectorPreview(path));
        context.Close(); context.Open(first.Root);
        Assert.Equal(path, context.Resources!.Graphics.Find(id));
    }
}