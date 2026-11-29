using System.Xml;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV01B02F03
{
    private const string Source = "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect x='10' y='10' width='40' height='40' fill='#ff0000'/><circle cx='30' cy='30' r='10' fill='#0000ff'/></svg>";

    [Fact]
    public void PreviewIsIndependentAndCommitReusesValidatedMesh()
    {
        var doc = new XyvDocument(); doc.ApplySource(Source);
        string before = doc.Svg; var mesh = doc.Mesh;
        var preview = XyvDocument.ParsePreview(before.Replace("#ff0000", "#00ff00"));
        Assert.NotSame(mesh, preview.Mesh);
        Assert.Contains("#00ff00", preview.Svg);
        Assert.Equal(before, doc.Svg); Assert.Same(mesh, doc.Mesh);
        Assert.False(preview.CanUndo);
        Assert.True(doc.ApplyPreview(preview)); Assert.Same(preview.Mesh, doc.Mesh);
        doc.Undo(); Assert.Equal(before, doc.Svg); Assert.Same(mesh, doc.Mesh);
        doc.Redo(); Assert.Same(preview.Mesh, doc.Mesh);
    }

    [Fact]
    public void InvalidAndEquivalentPreviewDoNotChangeCommittedHistory()
    {
        var doc = new XyvDocument(); doc.ApplySource(Source);
        doc.AddCircle(70, 70, 10); doc.Undo();
        string before = doc.Svg; var mesh = doc.Mesh;
        Assert.Throws<XmlException>(() => XyvDocument.ParsePreview("<svg>"));
        Assert.Throws<InvalidDataException>(() => XyvDocument.ParsePreview(Source.Replace("rect", "text")));
        Assert.False(doc.ApplyPreview(XyvDocument.ParsePreview(before)));
        Assert.True(doc.CanRedo); Assert.Equal(before, doc.Svg); Assert.Same(mesh, doc.Mesh);
        doc.Redo(); Assert.Equal(3, doc.Layers.Count);
    }

    [Fact]
    public void RenamePersistsInSvgWithoutChangingGeometryAndSupportsUndo()
    {
        var doc = new XyvDocument(); doc.ApplySource(Source);
        var original = doc.Mesh!.Vertices.ToArray();
        doc.RenameLayer(0, "外框 & 装甲");
        Assert.Equal("外框 & 装甲", doc.LayerInfos[0].Label);
        Assert.Contains("外框 &amp; 装甲", doc.Svg);
        Assert.Equal(original, doc.Mesh!.Vertices.ToArray());
        using var stream = new MemoryStream(); doc.Export(stream); stream.Position = 0;
        var imported = new XyvDocument(); imported.Open(stream);
        Assert.Equal("外框 & 装甲", imported.LayerInfos[0].Label);
        doc.Undo(); Assert.Null(doc.LayerInfos[0].Label);
        doc.Redo(); Assert.Equal("外框 & 装甲", doc.LayerInfos[0].Label);
        Assert.Throws<ArgumentException>(() => doc.RenameLayer(0, " "));
    }

    [Fact]
    public void OrderingAndDeleteChangeRealDrawOrderAndUndoRestoresNames()
    {
        var doc = new XyvDocument(); doc.ApplySource(Source);
        doc.RenameLayer(0, "外框"); doc.RenameLayer(1, "符号");
        var before = doc.Mesh!.Vertices.ToArray();
        doc.MoveLayer(0, 1);
        Assert.Equal(new[] { "circle", "rect" }, doc.Layers);
        Assert.Equal("外框", doc.LayerInfos[1].Label);
        Assert.Equal(1f, before[3]); Assert.Equal(1f, doc.Mesh!.Vertices.Span[5]);
        var moved = doc.Mesh;
        doc.MoveLayer(1, 1); Assert.Same(moved, doc.Mesh);
        doc.Delete(1); Assert.Single(doc.Layers);
        doc.Undo(); Assert.Same(moved, doc.Mesh); Assert.Equal("外框", doc.LayerInfos[1].Label);
        doc.Undo(); Assert.Equal(before, doc.Mesh!.Vertices.ToArray());
        doc.Redo(); Assert.Equal(new[] { "circle", "rect" }, doc.Layers);
    }
}