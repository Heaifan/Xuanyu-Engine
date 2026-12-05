using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyv;
using XuanYu.Editor.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA03R01Drop
{
    private const string Svg = "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 20 20'><rect x='0' y='0' width='20' height='20'/></svg>";
    [Fact]
    public void GraphicDropRegistersOnceAndKeepsIdentityOnRepeatedDrop()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        string external = Path.Combine(temp.Root, "icon.svg"); File.WriteAllText(external, Svg);
        string path = resources.ImportGraphicFile(external); Guid id = resources.ReadIdentity(path)!.Value;
        Assert.Equal(path, resources.ImportGraphicFile(external));
        Assert.Equal(path, resources.ImportGraphicFile(path));
        Assert.Equal(id, resources.ReadIdentity(path)); Assert.Single(resources.Graphics.Search(""));
        File.WriteAllText(external, Svg.Replace("width='20'", "width='10'"));
        Assert.Throws<IOException>(() => resources.ImportGraphicFile(external));
        Assert.Equal(Svg, File.ReadAllText(path)); Assert.Equal(id, resources.ReadIdentity(path));
    }
    [Fact]
    public void DroppedSourceLayerKeepsAnimationAndRealUndoRedo()
    {
        var doc = XyvDocument.CreateBlank();
        string animated = Svg.Replace("height='20'/>", "height='20'><animate attributeName='x' from='0' to='10' dur='1s'/></rect>");
        doc.AppendSourceLayer(animated, new XyvPoint(40, 50));
        Assert.Single(doc.Animations); Assert.NotEmpty(doc.Layers);
        string after = doc.Svg;
        doc.Undo(); Assert.Empty(doc.Layers); Assert.Empty(doc.Animations);
        doc.Redo(); Assert.Equal(after, doc.Svg); Assert.Single(doc.Animations);
    }

    [Fact]
    public void IndependentXysPackagesCombineThroughRealImportAndRejectDuplicateIds()
    {
        string first = XysEditDocument.Blank.Replace("\"properties\":[]",
            "\"properties\":[{\"id\":\"property.a\",\"name\":\"甲\",\"type\":\"Int32\",\"default\":1}]");
        string second = first.Replace("property.a", "property.b").Replace("甲", "乙");
        var target = new XysEditDocument();
        target.ApplyImport(target.PrepareImport(XysExternalImport.Combine([first, second]), XysImportMode.Create));
        Assert.Equal(2, target.Package.Properties.Count);
        Assert.Throws<InvalidDataException>(() => XysExternalImport.Combine([first, first]));
        Assert.True(target.Undo()); Assert.Empty(target.Package.Properties);
        Assert.True(target.Redo()); Assert.Equal(2, target.Package.Properties.Count);
    }
    [Fact]
    public void PlainJsonDropRegistersOriginalAndDoesNotDuplicateExistingProjectFile()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        string external = Path.Combine(temp.Root, "notes.json"); File.WriteAllText(external, "{\"test\":1}");
        string target = resources.ImportLooseJson(external, resources.Project.RootPath);
        var id = resources.ReadIdentity(target);
        Assert.NotNull(id); Assert.Equal("{\"test\":1}", File.ReadAllText(target));
        Assert.Equal(target, resources.ImportLooseJson(target, resources.Project.RootPath));
        Assert.Equal(id, resources.ReadIdentity(target));
    }
}