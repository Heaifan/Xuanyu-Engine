using System.Xml.Linq;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA03A : IDisposable
{
    private readonly DirectoryInfo _dir=Directory.CreateTempSubdirectory("xya-03a-");
    private VectorAssetLibrary Library=>new(_dir.FullName);
    private static XyvDocument Composite()=>XyvDocument.CreateSymbol(SymbolDocumentKind.Composite);
    private string Element(string name,bool animated=false)
    {
        var doc=new XyvDocument();
        doc.ApplySource(animated
            ? "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect x='10' y='10' width='30' height='30' fill='red'><animate attributeName='x' from='10' to='50' dur='2s' fill='freeze'/></rect></svg>"
            : "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect x='10' y='10' width='30' height='30'/></svg>");
        return Library.SaveTyped("",name,doc);
    }
    [Fact]
    public void FiftyReferencesPersistWithoutGeometryAndReload()
    {
        var star=new XyvDocument();
        star.ApplySource("<svg xmlns='http://www.w3.org/2000/svg' viewBox='-1 -1 2 2'><polygon fill='white' points='0,-1 .2245,-.309 .9511,-.309 .3633,.118 .5878,.809 0,.382 -.5878,.809 -.3633,.118 -.9511,-.309 -.2245,-.309'/></svg>");
        string part=Library.SaveTyped("","Star",star); Guid id=Library.GetOrCreateId(part);
        var doc=Composite(); for(int i=0;i<50;i++) doc.AddReference(Library,id,new(i*4,50));
        string path=Library.SaveTyped("","Flag",doc);
        var root=XElement.Load(path); var ns=root.Name.Namespace;
        Assert.Empty(root.Descendants(ns+"polygon")); Assert.Empty(root.Descendants(ns+"defs"));
        Assert.Equal(50,root.Descendants(ns+"use").Count());
        Assert.Equal(VectorAssetLibrary.Elements,Library.FolderOf(part));
        Assert.Equal(VectorAssetLibrary.Composites,Library.FolderOf(path));
        var loaded=Composite(); Library.OpenAsset(path,loaded); Assert.Equal(50,loaded.Layers.Count);
        Assert.True(loaded.HasDrawable); Assert.Equal(id,Assert.Single(loaded.ReferenceIds));
        star.ApplySource(star.Svg.Replace("white","red")); Library.Update(part,star);
        Assert.True(loaded.RefreshReferences(Library)); Assert.Contains("red",loaded.Svg);
        Assert.DoesNotContain("red",File.ReadAllText(path));
        Assert.Throws<InvalidOperationException>(()=>Library.Move(part,VectorAssetLibrary.Composites,"Star"));
    }
    [Fact]
    public void AnimationIsResolvedFromSourceIncludingNestedAssembly()
    {
        string part=Element("Animated",true); Guid id=Library.GetOrCreateId(part);
        var doc=Composite(); doc.AddReference(Library,id);
        string a=Library.SaveTyped("","A",doc);
        var nested=Composite(); nested.AddReference(Library,Library.GetOrCreateId(a));
        string b=Library.SaveTyped("","B",nested);
        Assert.DoesNotContain("animate",File.ReadAllText(a)); Assert.DoesNotContain("animate",File.ReadAllText(b));
        var opened=Composite(); Library.OpenAsset(b,opened);
        var playback=opened.CreatePlayback(); Assert.Empty(playback.Diagnostics); Assert.Equal(1,playback.TrackCount);
        Assert.Throws<InvalidOperationException>(()=>opened.DeleteAnimationChannel(0));
        Assert.Throws<InvalidOperationException>(()=>opened.SetAnimationKeyValue(0,0,"12"));
        var frame=XElement.Parse(playback.EvaluateSvg(1)); var ns=frame.Name.Namespace;
        Assert.Equal("30",(string?)Assert.Single(frame.Descendants(ns+"rect")).Attribute("x"));
        using var snapshot=Library.OpenResolved(b,baseFrame:true);
        Assert.Empty(XElement.Load(snapshot).Descendants(ns+"animate"));
    }
    [Fact]
    public void CombinationRejectsLocalGeometryAndRetainsOldFile()
    {
        string part=Element("Part"); var doc=Composite(); doc.AddReference(Library,Library.GetOrCreateId(part));
        string path=Library.SaveTyped("","Assembly",doc); string before=File.ReadAllText(path);
        doc.AddCircle(50,50,5);
        Assert.Throws<InvalidOperationException>(()=>Library.Update(path,doc));
        Assert.Equal(before,File.ReadAllText(path));
    }
    public void Dispose()=>_dir.Delete(true);
}