using System.Text;
using XuanYu.Editor.Xyv;
using XuanYu.Render;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV01A
{
    [Fact]
    public void NewDocumentCanCreateAndExportRealMesh()
    {
        var doc = new XyvDocument();
        Assert.Null(doc.Mesh);
        doc.AddRectangle(10, 20, 40, 30);
        doc.AddCircle(50, 50, 10);
        doc.AddLine(0, 0, 100, 100);
        Assert.Equal(new[] { "rect", "circle", "line" }, doc.Layers);
        using var target = new MemoryStream();
        doc.Export(target); target.Position = 0;
        var mesh = SvgMeshReader.Read("asset", target);
        Assert.Equal(doc.Mesh!.Vertices.ToArray(), mesh.Vertices.ToArray());
        Assert.True(mesh.TriangleCount > 0);
    }

    [Fact]
    public void EditMovesActualGeometryAndHistoryRestoresMesh()
    {
        var doc = new XyvDocument();
        doc.AddRectangle(10, 10, 20, 20);
        var original = doc.Mesh!;
        doc.Translate(0, 10, 20);
        var moved = doc.Mesh!;
        Assert.Equal(original.Vertices.Span[0] + .1f, moved.Vertices.Span[0], 5);
        Assert.Equal(original.Vertices.Span[1] + .2f, moved.Vertices.Span[1], 5);
        doc.Undo(); Assert.Same(original, doc.Mesh);
        doc.Redo(); Assert.Same(moved, doc.Mesh);
        doc.Undo(); doc.Delete(0);
        Assert.Null(doc.Mesh); Assert.False(doc.CanRedo);
        Assert.Throws<InvalidOperationException>(() => doc.Export(Stream.Null));
        doc.Undo(); Assert.Same(original, doc.Mesh);
    }

    [Fact]
    public void InvalidInputDoesNotChangeDocumentOrHistory()
    {
        var doc = new XyvDocument();
        doc.AddRectangle(10, 10, 20, 20);
        doc.AddCircle(50, 50, 10); doc.Undo();
        string before = doc.Svg;
        Assert.Throws<InvalidDataException>(() => doc.SetPaint(0, "invalid-color", "none", 1));
        Assert.Equal(before, doc.Svg); Assert.True(doc.CanRedo);
        using var unsupported = Source("<text>unsupported</text>");
        Assert.Throws<InvalidDataException>(() => doc.Open(unsupported));
        Assert.Equal(before, doc.Svg); Assert.True(doc.CanRedo);
    }

    [Fact]
    public void ImportedGroupsAndLayerOrderSurviveExport()
    {
        var doc = new XyvDocument();
        using var input = Source("<title>Asset</title><g><path d='M 0 0 L 10 0 L 10 10 Z'/></g><circle cx='50' cy='50' r='10'/>");
        doc.Open(input);
        Assert.False(doc.CanUndo);
        Assert.Equal(new[] { "g", "circle" }, doc.Layers);
        doc.BringToFront(0);
        Assert.Equal(new[] { "circle", "g" }, doc.Layers);
        doc.SetPaint(0, "#ff0000", "none", 0);
        using var output = new MemoryStream(); doc.Export(output); output.Position = 0;
        var reopened = new XyvDocument(); reopened.Open(output);
        Assert.Equal(doc.Layers.ToArray(), reopened.Layers.ToArray());
        Assert.Equal(doc.Mesh!.Vertices.ToArray(), reopened.Mesh!.Vertices.ToArray());
        Assert.Contains("<title>Asset</title>", reopened.Svg);
    }

    private static MemoryStream Source(string content) => new(Encoding.UTF8.GetBytes(
        $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'>{content}</svg>"));
}