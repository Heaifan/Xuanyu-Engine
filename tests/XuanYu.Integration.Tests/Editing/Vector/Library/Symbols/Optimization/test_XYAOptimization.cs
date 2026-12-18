using System.Numerics;
using System.Xml.Linq;
using XuanYu.Editor.Xyv;
using XuanYu.Render;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYAOptimization : IDisposable
{
    private readonly DirectoryInfo _dir=Directory.CreateTempSubdirectory("xya-opt-");
    private static XyvDocument Composite()=>XyvDocument.CreateSymbol(SymbolDocumentKind.Composite);
    private static XyvDocument Part(bool animated=false)
    {
        var doc=new XyvDocument();
        doc.ApplySource("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect x='10' y='10' width='30' height='30' fill='red'>" +
            (animated ? "<animate attributeName='x' from='10' to='50' dur='2s' fill='freeze'/>" : "") + "</rect></svg>");
        return doc;
    }
    [Fact]
    public void RepeatedStaticReferencesShareOneDefinitionAndParse()
    {
        var library=new VectorAssetLibrary(_dir.FullName); var part=Part();
        string path=library.SaveTyped("","Part",part); var id=library.GetOrCreateId(path);
        var doc=Composite(); for(int i=0;i<50;i++) doc.AddReference(library,id,new(i*4,50));
        var root=XElement.Parse(doc.Svg); var ns=root.Name.Namespace;
        Assert.Equal(50,root.Elements(ns+"use").Count()); Assert.Single(root.Descendants(ns+"rect"));
        Assert.Single(root.Elements(ns+"use").Select(n=>(string?)n.Attribute("href")).Distinct());
        Assert.Equal(1L,library.SourceParseCount); Assert.Equal(49L,library.SourceCacheHitCount);
        string assembly=library.SaveTyped("","Assembly",doc);
        Assert.Empty(XElement.Load(assembly).Descendants(ns+"defs"));
        var opened=Composite(); library.OpenAsset(assembly,opened);
        Assert.Single(XElement.Parse(opened.Svg).Descendants(ns+"rect"));
        Assert.Equal(50,opened.Layers.Count);
        part.AddCircle(50,50,5); library.Update(path,part);
        Assert.True(opened.RefreshReferences(library)); Assert.False(opened.RefreshReferences(library));
        Assert.Single(XElement.Parse(opened.Svg).Descendants(ns+"circle"));
    }
    [Fact]
    public void AnimatedInstancesKeepIndependentTargets()
    {
        var library=new VectorAssetLibrary(_dir.FullName);
        string path=library.SaveTyped("","Animated",Part(true)); var id=library.GetOrCreateId(path);
        var doc=Composite(); doc.AddReference(library,id); doc.AddReference(library,id);
        var root=XElement.Parse(doc.Svg); var ns=root.Name.Namespace;
        Assert.Equal(2,root.Elements(ns+"use").Select(n=>(string?)n.Attribute("href")).Distinct().Count());
        Assert.Equal(1L,library.SourceParseCount);
        var playback=doc.CreatePlayback(); Assert.Equal(2,playback.TrackCount); Assert.Empty(playback.Diagnostics);
        var frame=XElement.Parse(playback.EvaluateSvg(1));
        Assert.All(frame.Descendants(ns+"rect"),n=>Assert.Equal("30",(string?)n.Attribute("x")));
    }
    [Fact]
    public void StaticTransformsStayCompactAndPreserveOrder()
    {
        var doc=Part(); var before=doc.LayerBounds(0)!.Value.Center;
        doc.TransformLayer(0,Matrix3x2.CreateScale(2));
        for(int i=0;i<100;i++) doc.TransformLayer(0,Matrix3x2.CreateTranslation(1,2));
        var after=doc.LayerBounds(0)!.Value.Center;
        Assert.InRange(after.X-before.X*2,99.999,100.001);
        Assert.InRange(after.Y-before.Y*2,199.999,200.001);
        var node=XElement.Parse(doc.Svg).Descendants().Single(n=>n.Name.LocalName=="rect");
        string transform=(string)node.Attribute("transform")!;
        Assert.Single(transform.Split("matrix(",StringSplitOptions.None).Skip(1));
        doc.Undo(); Assert.InRange(doc.LayerBounds(0)!.Value.Center.X,after.X-1.001,after.X-.999);
    }
    [Fact]
    public void ManagedCatalogSharesMeshForIdenticalRevision()
    {
        var library=new VectorAssetLibrary(_dir.FullName); string path=library.SaveTyped("","Part",Part());
        var id=library.GetOrCreateId(path); var catalog=new SvgAssetCatalog();
        using var first=library.OpenResolved(path,true); using var second=library.OpenResolved(path,true);
        var a=catalog.RegisterManaged(path,id,first.ToArray()); var b=catalog.RegisterManaged(path,id,second.ToArray());
        Assert.Equal(a.Id,b.Id); Assert.Same(catalog.Resolve(a.Id),catalog.Resolve(b.Id)); Assert.Equal(1,catalog.LoadedCount);
    }
    public void Dispose()=>_dir.Delete(true);
}