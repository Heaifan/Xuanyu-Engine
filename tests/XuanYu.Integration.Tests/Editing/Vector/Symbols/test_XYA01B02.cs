using System.Numerics;
using System.Xml.Linq;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA01B02 : IDisposable
{
    private readonly DirectoryInfo _dir = Directory.CreateTempSubdirectory("xya-b02-");
    private VectorAssetLibrary Library => new(_dir.FullName);
    private (string Path,Guid Id) Part(string name)
    {
        var doc=XyvDocument.CreateSymbol(SymbolDocumentKind.Primitive); doc.AddRectangle(20,30,60,40);
        string path=Library.Save(name,doc); return (path,Library.GetOrCreateId(path));
    }
    private static XyvDocument Composite()=>XyvDocument.CreateSymbol(SymbolDocumentKind.Composite);
    private static XyvDocument Open(string path)
    { var doc=new XyvDocument(); using var stream=File.OpenRead(path); doc.Open(stream); return doc; }

    [Fact]
    public void ReferencesAreSingleLayersAndUndoable()
    {
        var part=Part("Frame"); var doc=Composite(); int i=doc.AddReference(Library,part.Id);
        Assert.Equal(0,i); Assert.Single(doc.Layers); Assert.Equal(part.Id,doc.ReferenceId(0)); Assert.True(doc.HasDrawable);
        var before=doc.LayerBounds(0)!.Value.Center;
        doc.TransformLayer(0,Matrix3x2.CreateTranslation(12,7));
        var after=doc.LayerBounds(0)!.Value.Center;
        Assert.InRange(after.X-before.X,11.99,12.01); Assert.InRange(after.Y-before.Y,6.99,7.01);
        doc.Undo(); Assert.Equal(part.Id,doc.ReferenceId(0)); doc.Undo(); Assert.Empty(doc.Layers);
        doc.Redo(); Assert.Equal(part.Id,doc.ReferenceId(0));
        doc.AddReference(Library,part.Id); Assert.Equal(2,doc.Layers.Count);
        doc.Delete(0); Assert.Single(doc.Layers); Assert.Equal(part.Id,doc.ReferenceId(0));
    }

    [Fact]
    public void SaveRenameRefreshAndDetach()
    {
        var part=Part("Frame"); var doc=Composite(); doc.AddReference(Library,part.Id);
        string path=Library.Save("Composite",doc); var loaded=Open(path);
        Assert.Equal(part.Id,loaded.ReferenceId(0)); Assert.True(loaded.HasDrawable);
        var moved=Library.Move(part.Path,"","NewFrame"); var edited=Open(moved); edited.AddCircle(50,50,6); Library.Update(moved,edited);
        Assert.True(loaded.RefreshReferences(Library)); Assert.False(loaded.RefreshReferences(Library));
        Assert.Contains("circle",loaded.Svg); Assert.Equal(part.Id,loaded.ReferenceId(0));
        Assert.Contains(path,Library.ReferencingAssets(part.Id)); Assert.Throws<InvalidOperationException>(()=>Library.Delete(moved));
        loaded.DetachReference(0); Assert.Empty(loaded.ReferenceIds); Assert.True(loaded.HasDrawable);
        Library.Update(path,loaded); Library.Delete(moved); Assert.True(Open(path).HasDrawable);
    }

    [Fact]
    public void NestedAssetsRefreshAndCycleIsRejected()
    {
        var part=Part("Frame"); var a=Composite(); a.AddReference(Library,part.Id);
        var ap=Library.Save("A",a); var aid=Library.GetOrCreateId(ap);
        var b=Composite(); b.AddReference(Library,aid); string bp=Library.Save("B",b); var bid=Library.GetOrCreateId(bp);
        Assert.Equal(new[]{aid},Open(bp).ReferenceIds.ToArray());
        var edited=Open(part.Path); edited.AddCircle(50,50,5); Library.Update(part.Path,edited);
        Assert.True(b.RefreshReferences(Library,bid)); Assert.Contains("circle",b.Svg);
        Assert.Throws<InvalidOperationException>(()=>a.AddReference(Library,bid,owner:aid));
        Assert.Single(a.Layers);
        a.AddReference(Library,bid); Assert.Throws<InvalidOperationException>(()=>Library.Update(ap,a));
        Assert.Single(Open(ap).Layers);
    }

    [Fact]
    public void ClipboardKeepsReferencesOnlyInComposite()
    {
        var part=Part("Frame"); var source=Composite(); source.AddReference(Library,part.Id);
        var target=Composite(); target.PasteLayers(source.CopyLayers([0]));
        Assert.Equal(part.Id,target.ReferenceId(0)); Assert.True(target.HasDrawable);
        var primitive=XyvDocument.CreateSymbol(SymbolDocumentKind.Primitive);
        Assert.Throws<InvalidOperationException>(()=>primitive.PasteLayers(source.CopyLayers([0])));
        Assert.Empty(primitive.Layers);
    }
    [Fact]
    public void ExternalSnapshotHasNoLibraryDependency()
    {
        var part=Part("Frame"); var doc=Composite(); doc.AddReference(Library,part.Id);
        var output=doc.CreateStandaloneSnapshot(); Assert.Empty(output.ReferenceIds);
        Assert.Equal(part.Id,doc.ReferenceId(0)); Assert.True(output.HasDrawable);
        using var stream=new MemoryStream(); output.Export(stream); stream.Position=0;
        var reopened=new XyvDocument(); reopened.Open(stream);
        Assert.Empty(reopened.ReferenceIds); Assert.True(reopened.HasDrawable);
    }
    public void Dispose()=>_dir.Delete(true);
}