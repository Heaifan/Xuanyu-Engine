using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV01CDR05
{
    [Theory]
    [InlineData("M0 0 C0 20 40 20 40 0",.27)]
    [InlineData("M0 0 Q20 40 40 0",.63)]
    public void ArbitrarySplitPreservesCurve(string data,double t)
    {
        var path=XyvPath.Parse(data); var original=Assert.Single(path.Curves);
        path.SplitAt(1,t); var parts=path.Curves; Assert.Equal(2,parts.Count);
        for(int i=0;i<=20;i++)
        {
            double u=i/20d; var expected=original.Evaluate(u);
            var actual=u<=t?parts[0].Evaluate(u/t):parts[1].Evaluate((u-t)/(1-t));
            Assert.InRange(Math.Abs(expected.X-actual.X),0,1e-4);
            Assert.InRange(Math.Abs(expected.Y-actual.Y),0,1e-4);
        }
    }
    [Fact]
    public void SmoothModePersistsAndOppositeHandleFollows()
    {
        var doc=new XyvDocument(); doc.AddPath("M0 0 L30 30 L60 0",false);
        doc.SetPathAnchorMode(0,1,XyvAnchorMode.Smooth);
        string before=doc.Svg; doc.MovePathHandle(0,2,0,new(40,30));
        var a=doc.PathHandles(0).Single(h=>h.Segment==1 && h.Slot==2).Position;
        Assert.Equal(30d,a.Y,4); Assert.True(a.X<30);
        doc.Undo(); Assert.Equal(before,doc.Svg);
        using var stream=new MemoryStream(); doc.Export(stream); stream.Position=0;
        var reopened=new XyvDocument(); reopened.Open(stream);
        reopened.MovePathHandle(0,2,0,new(40,30));
        Assert.Equal(30d,reopened.PathHandles(0).Single(h=>h.Segment==1 && h.Slot==2).Position.Y,4);
    }
    [Fact]
    public void SingleAndFreeModesExposeCorrectControls()
    {
        var path=XyvPath.Parse("M0 0 L30 30 L60 0"); path.SetAnchorMode(1,XyvAnchorMode.SingleIncoming);
        Assert.False(path.Handles.Single(h=>h.Segment==2 && h.Slot==0).IsVisible);
        path.SetAnchorMode(1,XyvAnchorMode.Curve);
        Assert.True(path.Handles.Single(h=>h.Segment==2 && h.Slot==0).IsVisible);
        path.SetAnchorMode(1,XyvAnchorMode.Straight);
        Assert.False(path.Handles.Single(h=>h.Segment==1 && h.Slot==2).IsVisible);
    }
    [Fact]
    public void ClosingEdgeAndStartDeletionRespectSubpath()
    {
        var path=XyvPath.Parse("M0 0 L30 0 L30 30 L0 30 Z M50 50 L60 50");
        path.SplitAt(4,.5); Assert.Contains("L 0 15 Z",path.ToString());
        path.DeleteAnchor(0); Assert.StartsWith("M 30 0",path.ToString());
        Assert.EndsWith("M 50 50 L 60 50",path.ToString());
        Assert.Throws<InvalidOperationException>(()=>path.DeleteAnchor(6));
    }
    [Fact]
    public void SourceWithoutEditorIdsStillMapsCommittedLayerLines()
    {
        const string source="""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100">
              <rect width="20" height="20" data-xyv-id="11111111111111111111111111111111"/>
              <circle cx="30" cy="30" r="10" data-xyv-id="22222222222222222222222222222222"/>
            </svg>
            """;
        var doc=new XyvDocument(); doc.ApplySource(source);
        var raw=source.Replace(" data-xyv-id=\"11111111111111111111111111111111\"","")
            .Replace(" data-xyv-id=\"22222222222222222222222222222222\"","");
        var lines=XyvSourceIndex.Lines(raw,doc.Tree);
        Assert.Equal(2,lines[doc.Tree[0].Id]); Assert.Equal(3,lines[doc.Tree[1].Id]);
    }
    [Fact]
    public void ClosedSeamHasOneVisibleAnchorAndLinkedHandles()
    {
        var path=XyvPath.Parse("M0 0 L20 0 L20 20 L0 20 Z");
        path.SetAnchorMode(0,XyvAnchorMode.Smooth);
        Assert.Equal(4,path.Handles.Count(h=>h.IsAnchor && h.IsVisible));
        path.MoveHandle(1,0,new(10,0));
        var incoming=path.Handles.Single(h=>h.Segment==4 && h.Slot==2).Position;
        Assert.Equal(0d,incoming.Y,4); Assert.True(incoming.X<0);
    }
}