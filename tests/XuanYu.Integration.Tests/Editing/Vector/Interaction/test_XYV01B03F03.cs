using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV01B03F03
{
    private const string Source = "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect x='10' y='20' width='40' height='20' transform='rotate(30 30 30)'/></svg>";

    [Fact]
    public void FrameRetainsLocalBoundsAfterRotation()
    {
        var doc = XyvDocument.ParsePreview(Source);
        var frame = doc.SelectionFrame(0)!.Value;
        Assert.Equal(40, frame.Bounds.Right - frame.Bounds.Left, 3);
        Assert.Equal(20, frame.Bounds.Bottom - frame.Bounds.Top, 3);
        var a = frame.Project(new(frame.Bounds.Left, frame.Bounds.Top));
        var b = frame.Project(new(frame.Bounds.Right, frame.Bounds.Top));
        Assert.Equal(20, b.Y - a.Y, 3);
    }

    [Fact]
    public void CornerResizeKeepsOppositeCornerFixedAndChangesBothAxes()
    {
        var doc = XyvDocument.ParsePreview(Source);
        var frame = doc.SelectionFrame(0)!.Value;
        var b = frame.Bounds;
        var start = frame.Project(new(b.Right, b.Bottom));
        var target = frame.Project(new(b.Right + 20, b.Bottom + 20));
        var draft = XyvResizeGesture.Preview(doc, 0, XyvHandle.BottomRight, start, target, false, false);
        var after = draft.SelectionFrame(0)!.Value;
        var fixedBefore = frame.Project(new(b.Left, b.Top));
        var fixedAfter = after.Project(new(after.Bounds.Left, after.Bounds.Top));
        Assert.Equal(fixedBefore.X, fixedAfter.X, 3); Assert.Equal(fixedBefore.Y, fixedAfter.Y, 3);
        var moved = after.Project(new(after.Bounds.Right, after.Bounds.Bottom));
        Assert.Equal(target.X, moved.X, 3); Assert.Equal(target.Y, moved.Y, 3);
        Assert.False(doc.CanUndo); Assert.True(doc.ApplyPreview(draft)); doc.Undo(); Assert.False(doc.CanUndo);
    }

    [Fact]
    public void EdgeResizeLeavesOtherAxisAndAltKeepsCenter()
    {
        var doc = XyvDocument.ParsePreview(Source);
        var frame = doc.SelectionFrame(0)!.Value; var b = frame.Bounds;
        var start = frame.Project(new(b.Right, b.Center.Y));
        var end = frame.Project(new(b.Right + 10, b.Center.Y + 5));
        var result = XyvResizeGesture.Preview(doc, 0, XyvHandle.Right, start, end, false, true);
        var next = result.SelectionFrame(0)!.Value;
        Assert.Equal(frame.Center.X, next.Center.X, 3); Assert.Equal(frame.Center.Y, next.Center.Y, 3);
        var top = next.Project(new(next.Bounds.Center.X, next.Bounds.Top));
        var original = frame.Project(new(b.Center.X, b.Top));
        Assert.Equal(original.X, top.X, 3); Assert.Equal(original.Y, top.Y, 3);
    }

    [Fact]
    public void ShiftCornerResizePreservesRatio()
    {
        var doc = XyvDocument.ParsePreview(Source);
        var f = doc.SelectionFrame(0)!.Value; var b = f.Bounds;
        var start = f.Project(new(b.Right, b.Bottom));
        var end = f.Project(new(b.Right + 20, b.Bottom + 2));
        var draft = XyvResizeGesture.Preview(doc, 0, XyvHandle.BottomRight, start, end, true, false);
        var next = draft.SelectionFrame(0)!.Value;
        var p = next.Project(new(b.Left, b.Top));
        var q = next.Project(new(b.Right, b.Top));
        var r = next.Project(new(b.Left, b.Bottom));
        double w = Math.Sqrt(Math.Pow(q.X - p.X, 2) + Math.Pow(q.Y - p.Y, 2));
        double h = Math.Sqrt(Math.Pow(r.X - p.X, 2) + Math.Pow(r.Y - p.Y, 2));
        Assert.Equal(2, w / h, 3);
    }

    [Fact]
    public void ShiftRotationSnapsDeltaToFifteenDegrees()
    {
        var doc = XyvDocument.ParsePreview(Source);
        var center = doc.SelectionFrame(0)!.Value.Center;
        double angle = 19 * Math.PI / 180;
        var result = XyvObjectGesture.Preview(doc, XyvTool.Rotate, 0,
            new(center.X + 10, center.Y), new(center.X + 10 * Math.Cos(angle), center.Y + 10 * Math.Sin(angle)), true);
        var frame = result.SelectionFrame(0)!.Value;
        Assert.Equal(45, Math.Atan2(frame.LocalToDocument.M12, frame.LocalToDocument.M11) * 180 / Math.PI, 3);
    }
}