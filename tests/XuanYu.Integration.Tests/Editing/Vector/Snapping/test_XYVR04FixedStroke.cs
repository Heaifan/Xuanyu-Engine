using System.Numerics;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYVR04FixedStroke
{
    private const string Line="<path d='M20 50L80 50' fill='none' stroke='black' stroke-width='4'/>";
    private static XyvDocument Document(string body)=>XyvDocument.ParsePreview(
        "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 200 200'>"+body+"</svg>");
    private static double Height(XyvDocument doc,int index)
    {
        var b=doc.LayerBounds(index)!.Value; return b.Bottom-b.Top;
    }
    private static void Four(XyvDocument doc,int index)=>Assert.InRange(Height(doc,index),3.999,4.001);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PathAndGroupScaleKeepActualStrokeAndUndo(bool group)
    {
        var doc=Document(group?"<g>"+Line+"</g>":Line); string before=doc.Svg;
        var draft=XyvObjectGesture.Preview(doc,XyvTool.Scale,0,new(80,50),new(110,50));
        Four(draft,0); Assert.True(draft.LayerBounds(0)!.Value.Right>doc.LayerBounds(0)!.Value.Right);
        Assert.Equal(before,doc.Svg); Assert.True(doc.ApplyPreview(draft));
        doc.Undo(); Assert.Equal(before,doc.Svg); doc.Redo(); Four(doc,0);
        Four(DocumentFromSvg(doc.Svg),0);
    }

    [Fact]
    public void NonUniformHandleResizeKeepsStroke()
    {
        var doc=Document(Line);
        var frame=doc.SelectionFrame(0)!.Value;
        var start=frame.Project(new(frame.Bounds.Right,frame.Bounds.Bottom));
        var draft=XyvResizeGesture.Preview(doc,0,XyvHandle.BottomRight,start,new(start.X+25,start.Y+10),false,false);
        Four(draft,0); Assert.Contains("non-scaling-stroke",draft.Svg);
    }

    [Fact]
    public void MultiSelectionScaleKeepsBothStrokes()
    {
        var doc=Document(Line+"<g transform='translate(0 50)'>"+Line+"</g>");
        var draft=XyvObjectGesture.Preview(doc,XyvTool.Scale,new[]{0,1},new(80,75),new(110,75));
        Four(draft,0); Four(draft,1);
    }

    [Fact]
    public void SharedSvgUseOnlyLocksSelectedInstance()
    {
        var doc=Document("<defs><g id='part'>"+Line+"</g></defs><use href='#part'/><use href='#part' transform='translate(0 20) scale(1 2)'/>");
        double other=Height(doc,1);
        doc.TransformLayer(0,Matrix3x2.CreateScale(2,3),lockStroke:true);
        Four(doc,0); Assert.InRange(Height(doc,1),other-.001,other+.001);
        string locked=doc.Svg;
        doc.TransformLayer(0,Matrix3x2.CreateScale(.5f,2),lockStroke:true);
        Four(doc,0); Assert.Equal(locked.Split("id=\"copy_").Length,doc.Svg.Split("id=\"copy_").Length);
    }

    [Fact]
    public void ManagedReferenceLockSurvivesReloadAndReset()
    {
        using var fixture=new TempLibrary(); var library=fixture.Library;
        string source=library.SaveTyped("","Part",Document(Line)); string original=File.ReadAllText(source);
        var doc=XyvDocument.CreateSymbol(SymbolDocumentKind.Composite); var id=library.GetOrCreateId(source);
        doc.AddReference(library,id,new(50,50)); doc.AddReference(library,id,new(150,50));
        doc.TransformLayer(0,Matrix3x2.CreateScale(.5f,3,new Vector2(50,50)),lockStroke:true);
        Four(doc,0); Four(doc,1); Assert.Equal(original,File.ReadAllText(source));
        string assembly=library.SaveTyped("","Assembly",doc); Assert.DoesNotContain("<path",File.ReadAllText(assembly));
        var reopened=XyvDocument.CreateSymbol(SymbolDocumentKind.Composite); library.OpenAsset(assembly,reopened);
        Four(reopened,0); reopened.SetReferencePaint(library,0,"stroke-width","7");
        Assert.InRange(Height(reopened,0),6.999,7.001);
        reopened.ResetReferencePaint(library,0); Four(reopened,0); Four(reopened,1);
    }

    private static XyvDocument DocumentFromSvg(string svg)=>XyvDocument.ParsePreview(svg);
    private sealed class TempLibrary : IDisposable
    {
        private readonly DirectoryInfo _dir=Directory.CreateTempSubdirectory("xyv-r04-");
        public VectorAssetLibrary Library=>new(_dir.FullName);
        public void Dispose()=>_dir.Delete(true);
    }
}