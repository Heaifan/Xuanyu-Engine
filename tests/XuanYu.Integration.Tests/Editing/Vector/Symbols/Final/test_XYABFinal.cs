using System.Numerics;
using System.Xml.Linq;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYABFinal : IDisposable
{
    private readonly DirectoryInfo _dir=Directory.CreateTempSubdirectory("xya-final-");
    private VectorAssetLibrary Library=>new(_dir.FullName);
    private static XyvDocument Combo()=>XyvDocument.CreateSymbol(SymbolDocumentKind.Composite);
    private static Guid Element(VectorAssetLibrary library,string name,string body)
    {
        var doc=new XyvDocument(); doc.ApplySource("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'>"+body+"</svg>");
        return library.GetOrCreateId(library.SaveTyped("",name,doc));
    }
    [Fact]
    public void FixedStrokeRemainsFourDocumentUnitsAfterNonUniformScale()
    {
        var library=Library; var id=Element(library,"line","<path d='M20 50L80 50' fill='none' stroke='black' stroke-width='4'/>");
        var doc=Combo(); doc.AddReference(library,id,new(50,50)); doc.AddReference(library,id,new(150,50));
        doc.SetReferenceStrokeSpace(library,[0,1],true); doc.SetReferencePaint(library,[0,1],"stroke-width","4");
        doc.TransformLayer(0,Matrix3x2.CreateScale(.5f,3,new Vector2(50,50)));
        foreach(int i in new[]{0,1}) { var b=doc.LayerBounds(i)!.Value; Assert.InRange(b.Bottom-b.Top,3.999,4.001); }
        Assert.Equal("4",doc.ReferencePaintValue(1,"stroke-width"));
        doc.SetReferencePaint(library,[0,1],"stroke","red"); Assert.Equal("red",doc.ReferencePaintValue(0,"stroke"));
        doc.Undo(); Assert.Equal("black",doc.ReferencePaintValue(1,"stroke"));
    }
    [Fact]
    public void ClipFollowsMaskAndStorageContainsOnlyRelation()
    {
        var library=Library; var mask=Element(library,"diamond","<path d='M50 10L90 50 50 90 10 50Z' fill='red'/>");
        var cross=Element(library,"cross","<path d='M0 0L100 100 M100 0L0 100' fill='none' stroke='black' stroke-width='3'/>");
        var doc=Combo(); doc.AddReference(library,mask,new(50,50)); doc.AddReference(library,cross,new(50,50));
        var original=doc.LayerBounds(1)!.Value; doc.SetReferenceClip(1,0);
        var clipped=doc.LayerBounds(1)!.Value; Assert.True(clipped.Right-clipped.Left<original.Right-original.Left);
        doc.TransformLayer(0,Matrix3x2.CreateTranslation(10,0)); Assert.True(doc.LayerBounds(1)!.Value.Center.X>clipped.Center.X);
        string file=library.SaveTyped("","assembly",doc); var stored=XElement.Load(file);
        Assert.Single(stored.Descendants().Attributes("data-xya-clip"));
        Assert.DoesNotContain(stored.Descendants(),n=>n.Name.LocalName is "path" or "defs" or "clipPath");
        var opened=Combo(); library.OpenAsset(file,opened); Assert.NotNull(opened.ReferenceClip(1));
        var exported=XElement.Parse(opened.CreateStandaloneSnapshot().Svg); Assert.Contains(exported.Descendants(),n=>n.Name.LocalName=="clipPath");
        opened.SetReferenceClip(1,null); Assert.Null(opened.ReferenceClip(1));
        Assert.InRange(opened.LayerBounds(1)!.Value.Right,original.Right-.001,original.Right+.001);
    }
    [Fact]
    public void SeparateBezierPathsKeepIndependentControlPointOverrides()
    {
        var library=Library; var id=Element(library,"curve","<path d='M10 10C20 5 30 5 40 10' fill='none' stroke='black'/><path d='M50 50L80 80' fill='none' stroke='black'/>");
        var doc=Combo(); doc.AddReference(library,id,new(50,50)); doc.AddReference(library,id,new(150,50));
        var h=doc.PathHandles(0).First(p=>!p.IsAnchor); var other=doc.PathHandles(1).First(p=>!p.IsAnchor);
        doc.MovePathHandle(0,h.Segment,h.Slot,new(h.Position.X+5,h.Position.Y+7));
        Assert.Equal(other.Position,doc.PathHandles(1).First(p=>!p.IsAnchor).Position);
        string file=library.SaveTyped("","curveCombo",doc); var opened=Combo(); library.OpenAsset(file,opened);
        var moved=opened.PathHandles(0).First(p=>!p.IsAnchor); Assert.Equal(h.Position.X+5,moved.Position.X,4);
        Assert.Equal(h.Position.Y+7,moved.Position.Y,4);
    }
    [Fact]
    public void SourceAnimationClockIsIndependentAndPersists()
    {
        var library=Library; var id=Element(library,"anim","<rect x='10' y='10' width='20' height='20'><animate attributeName='x' from='10' to='50' dur='2s' fill='freeze'/></rect>");
        var doc=Combo(); doc.AddReference(library,id); doc.AddReference(library,id); doc.SetReferenceClock(library,1,2,.5);
        string file=library.SaveTyped("","animation",doc); var opened=Combo(); library.OpenAsset(file,opened);
        var playback=opened.CreatePlayback(); Assert.Empty(playback.Diagnostics); Assert.Equal(2,playback.TrackCount);
        var rects=XElement.Parse(playback.EvaluateSvg(1.25)).Descendants().Where(n=>n.Name.LocalName=="rect").ToArray();
        Assert.Equal("35",(string?)rects[0].Attribute("x")); Assert.Equal("40",(string?)rects[1].Attribute("x"));
    }
    public void Dispose()=>_dir.Delete(true);
}