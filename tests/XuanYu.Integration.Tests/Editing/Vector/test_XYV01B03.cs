using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV01B03
{
    private const string Source = "<svg xmlns='http://www.w3.org/2000/svg' viewBox='10 20 100 80'><rect x='20' y='30' width='60' height='40'/><circle cx='50' cy='50' r='10' fill='none' stroke='#000000' stroke-width='2'/></svg>";

    [Fact]
    public void PickUsesActualGeometryAndTopmostOrder()
    {
        var doc = XyvDocument.ParsePreview(Source);
        Assert.Equal(0, doc.PickLayer(new(50, 50)));
        Assert.Equal(1, doc.PickLayer(new(60, 50)));
        Assert.Equal(-1, doc.PickLayer(new(90, 80)));
        doc.MoveLayer(1, 0);
        Assert.Equal(1, doc.PickLayer(new(60, 50)));
    }

    [Fact]
    public void DrawingPreviewDoesNotChangeDocumentAndCommitIsOneUndo()
    {
        var doc = new XyvDocument();
        var preview = XyvObjectGesture.Preview(doc, XyvTool.Rectangle, -1, new(60, 70), new(20, 30));
        Assert.Empty(doc.Layers); Assert.False(doc.CanUndo);
        Assert.Equal(0, preview.PickLayer(new(40, 50)));
        Assert.True(doc.ApplyPreview(preview)); Assert.Single(doc.Layers);
        doc.Undo(); Assert.Empty(doc.Layers); Assert.False(doc.CanUndo);
        doc.Redo(); Assert.Single(doc.Layers);
    }

    [Fact]
    public void TransformsRespectRootAndExistingLayerTransform()
    {
        var doc = XyvDocument.ParsePreview("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100' transform='scale(2)'><rect x='5' y='5' width='10' height='10' transform='translate(2 0)'/></svg>");
        var before = doc.LayerBounds(0)!.Value;
        var preview = XyvObjectGesture.Preview(doc, XyvTool.Move, 0, new(20, 20), new(25, 23));
        var after = preview.LayerBounds(0)!.Value;
        Assert.Equal(before.Left + 5, after.Left, 4); Assert.Equal(before.Top + 3, after.Top, 4);
        Assert.Equal(before, doc.LayerBounds(0)!.Value);
        Assert.True(doc.ApplyPreview(preview)); doc.Undo(); Assert.Equal(before, doc.LayerBounds(0)!.Value);
    }

    [Fact]
    public void RotateAndScaleUseSelectedCenter()
    {
        var doc = XyvDocument.ParsePreview(Source);
        var b = doc.LayerBounds(0)!.Value; var c = b.Center;
        var rotated = XyvObjectGesture.Preview(doc, XyvTool.Rotate, 0, new(c.X + 10, c.Y), new(c.X, c.Y + 10));
        var rb = rotated.LayerBounds(0)!.Value;
        Assert.Equal(b.Right - b.Left, rb.Bottom - rb.Top, 3);
        var scaled = XyvObjectGesture.Preview(doc, XyvTool.Scale, 0, new(c.X + 10, c.Y), new(c.X + 20, c.Y));
        var sb = scaled.LayerBounds(0)!.Value;
        Assert.Equal((b.Right - b.Left) * 2, sb.Right - sb.Left, 3);
        Assert.Equal(c.X, sb.Center.X, 3);
    }

    [Fact]
    public void DrawingInRootTransformedDocumentUsesDocumentCoordinates()
    {
        var doc = XyvDocument.ParsePreview("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100' transform='scale(2)'><rect x='1' y='1' width='2' height='2'/></svg>");
        var draft = XyvObjectGesture.Preview(doc, XyvTool.Rectangle, -1, new(20, 30), new(40, 50));
        var bounds = draft.LayerBounds(1)!.Value;
        Assert.Equal(19.5, bounds.Left, 4); Assert.Equal(50.5, bounds.Bottom, 4);
        Assert.Equal(1, draft.PickLayer(new(30, 40)));
        Assert.Single(doc.Layers);
    }

    [Fact]
    public void CircleLineAndDegenerateRectangleUseProductionDocument()
    {
        var doc = new XyvDocument();
        var circle = XyvObjectGesture.Preview(doc, XyvTool.Circle, -1, new(20, 20), new(30, 20));
        Assert.Equal("circle", Assert.Single(circle.Layers));
        var line = XyvObjectGesture.Preview(doc, XyvTool.Line, -1, new(20, 20), new(40, 40));
        Assert.Equal("line", Assert.Single(line.Layers));
        Assert.Equal(0, line.PickLayer(new(30, 30)));
        Assert.Empty(XyvObjectGesture.Preview(doc, XyvTool.Rectangle, -1, new(20, 20), new(20, 30)).Layers);
    }
}