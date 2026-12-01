using System.Xml.Linq;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYAInstanceEditing : IDisposable
{
    private readonly DirectoryInfo _dir=Directory.CreateTempSubdirectory("xya-instance-");
    private static XyvDocument Part(string body)
    {
        var doc=new XyvDocument(); doc.ApplySource("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'>"+body+"</svg>"); return doc;
    }
    private static XElement Definition(XyvDocument doc,int index)
    {
        var root=XElement.Parse(doc.Svg); var href=(string)root.Elements(root.Name.Namespace+"use").ElementAt(index).Attribute("href")!;
        return root.Descendants().Single(n=>(string?)n.Attribute("id")==href[1..]);
    }
    [Fact]
    public void PaintOverrideIsIndependentAndSurvivesStorage()
    {
        var library=new VectorAssetLibrary(_dir.FullName);
        string source=library.SaveTyped("","part",Part("<rect x='10' y='10' width='80' height='60' fill='red' stroke='black' stroke-width='3'/><path d='M10 10L90 70' fill='none' stroke='black'/>"));
        var id=library.GetOrCreateId(source); var doc=XyvDocument.CreateSymbol(SymbolDocumentKind.Composite);
        doc.AddReference(library,id); doc.AddReference(library,id);
        doc.SetReferencePaint(library,0,"fill","#80cfff"); doc.SetReferencePaint(library,0,"stroke-width","5");
        Assert.Equal("#80cfff",(string?)Definition(doc,0).Descendants().Single(n=>n.Name.LocalName=="rect").Attribute("fill"));
        Assert.Equal("red",(string?)Definition(doc,1).Descendants().Single(n=>n.Name.LocalName=="rect").Attribute("fill"));
        Assert.Equal("none",(string?)Definition(doc,0).Descendants().Single(n=>n.Name.LocalName=="path").Attribute("fill"));
        Assert.Equal("5",(string?)Definition(doc,0).Descendants().Single(n=>n.Name.LocalName=="rect").Attribute("stroke-width"));
        string file=library.SaveTyped("","combo",doc); Assert.DoesNotContain(XElement.Load(file).Descendants(),n=>n.Name.LocalName=="defs");
        var opened=new XyvDocument(); library.OpenAsset(file,opened);
        Assert.Equal("#80cfff",opened.ReferencePaintValue(0,"fill"));
        opened.ResetReferencePaint(library,0); Assert.Equal("red",opened.ReferencePaintValue(0,"fill"));
        opened.Undo(); Assert.Equal("#80cfff",opened.ReferencePaintValue(0,"fill"));
    }
    [Fact]
    public void SingleStraightPathAnchorOverrideKeepsOtherReferenceAndRoundTrips()
    {
        var library=new VectorAssetLibrary(_dir.FullName);
        string source=library.SaveTyped("","cross",Part("<path d='M10 10L90 90 M90 10L10 90' stroke='black' stroke-width='3' fill='none'/>"));
        var id=library.GetOrCreateId(source); var doc=XyvDocument.CreateSymbol(SymbolDocumentKind.Composite);
        doc.AddReference(library,id,new(50,50)); doc.AddReference(library,id,new(150,50));
        var first=doc.PathHandles(0).First(); var other=doc.PathHandles(1).First();
        doc.MovePathHandle(0,first.Segment,first.Slot,new(first.Position.X+8,first.Position.Y+6));
        Assert.Equal(other.Position,doc.PathHandles(1).First().Position);
        Assert.Equal(first.Position.X+8,doc.PathHandles(0).First().Position.X,4);
        string file=library.SaveTyped("","combo",doc);
        var saved=XElement.Load(file); Assert.DoesNotContain(saved.Descendants(),n=>n.Name.LocalName=="path");
        Assert.Single(saved.Descendants().Attributes("data-xya-node-offsets"));
        var opened=new XyvDocument(); library.OpenAsset(file,opened);
        Assert.Equal(first.Position.X+8,opened.PathHandles(0).First().Position.X,4);
        opened.ResetReferenceNodes(library,0); Assert.Equal(first.Position.X,opened.PathHandles(0).First().Position.X,4);
    }
    [Fact]
    public void AnimatedSourceRetainsTrackAfterInstanceColorChange()
    {
        var library=new VectorAssetLibrary(_dir.FullName);
        string source=library.SaveTyped("","animated",Part("<rect x='10' y='10' width='30' height='30' fill='red'><animate attributeName='x' from='10' to='50' dur='2s' fill='freeze'/></rect>"));
        var doc=XyvDocument.CreateSymbol(SymbolDocumentKind.Composite); doc.AddReference(library,library.GetOrCreateId(source));
        doc.SetReferencePaint(library,0,"fill","blue");
        var playback=doc.CreatePlayback(); Assert.Empty(playback.Diagnostics); Assert.Equal(1,playback.TrackCount);
        var frame=XElement.Parse(playback.EvaluateSvg(1)); var rect=frame.Descendants().Single(n=>n.Name.LocalName=="rect");
        Assert.Equal("30",(string?)rect.Attribute("x")); Assert.Equal("blue",(string?)rect.Attribute("fill"));
    }
    [Fact]
    public void VisibleAndSelectedExportDoNotModifySource()
    {
        var doc=Part("<rect x='0' y='0' width='10' height='10'/><rect x='20' y='20' width='10' height='10' display='none'/><circle cx='50' cy='50' r='5'/>");
        var original=doc.Svg; var visible=doc.ExtractVisibleAsset(); var selected=doc.ExtractAssetSelection([2]);
        Assert.Equal(2,visible.Layers.Count); Assert.Single(selected.Layers); Assert.Equal("circle",selected.Layers[0]); Assert.Equal(original,doc.Svg);
    }
    public void Dispose()=>_dir.Delete(true);
}