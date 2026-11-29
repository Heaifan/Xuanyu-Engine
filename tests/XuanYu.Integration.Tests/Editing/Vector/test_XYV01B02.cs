using System.Xml;
using XuanYu.Editor.Xyv;
using XuanYu.Render;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV01B02
{
    private const string Rect = "<rect x='10' y='20' width='30' height='20' fill='#ff0000'/>";
    private const string Circle = "<circle cx='50' cy='50' r='10'/>";
    private static string Svg(string inner) => $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='-10 20 200 80'>{inner}</svg>";

    [Fact]
    public void ApplySourceIsOneUndoableEditAndKeepsRealMesh()
    {
        var doc = new XyvDocument(); doc.AddCircle(50, 50, 10);
        var before = doc.Mesh; string old = doc.Svg;
        Assert.True(doc.ApplySource(Svg(Rect)));
        var after = doc.Mesh; string current = doc.Svg;
        Assert.Equal(new SvgViewBox(-10, 20, 200, 80), doc.ViewBox);
        Assert.Equal(new[] { "rect" }, doc.Layers);
        using var output = new MemoryStream(); doc.Export(output); output.Position = 0;
        Assert.Equal(after!.Vertices.ToArray(), SvgMeshReader.Read("test", output).Vertices.ToArray());
        doc.Undo(); Assert.Same(before, doc.Mesh); Assert.Equal(old, doc.Svg);
        doc.Redo(); Assert.Same(after, doc.Mesh); Assert.Equal(current, doc.Svg);
    }

    [Fact]
    public void SourceReflectsVisualEditsAndNoOpKeepsRedo()
    {
        var doc = new XyvDocument(); doc.ApplySource(Svg(Rect));
        doc.Translate(0, 5, -2); doc.AddCircle(50, 50, 10); doc.Undo();
        string source = doc.Svg;
        Assert.Contains("translate(5 -2)", source);
        Assert.False(doc.ApplySource(source)); Assert.True(doc.CanRedo);
        doc.Redo(); Assert.Equal(new[] { "rect", "circle" }, doc.Layers);
        doc.Undo(); Assert.Equal(source, doc.Svg);
        Assert.True(doc.ApplySource(Svg(Circle))); Assert.False(doc.CanRedo);
    }

    [Fact]
    public void BadXmlAndUnsupportedSvgLeaveDocumentAndRedoUntouched()
    {
        var doc = new XyvDocument(); doc.ApplySource(Svg(Rect));
        doc.ApplySource(Svg(Circle)); doc.Undo();
        string source = doc.Svg; var mesh = doc.Mesh;
        Assert.Throws<XmlException>(() => doc.ApplySource("<svg>"));
        Assert.Throws<InvalidDataException>(() => doc.ApplySource(Svg("<text>bad</text>")));
        Assert.Throws<InvalidDataException>(() => doc.ApplySource("<other viewBox='0 0 10 10'/>"));
        Assert.Throws<XmlException>(() => doc.ApplySource("<!DOCTYPE svg [<!ENTITY x 'bad'>]>" + Svg(Rect)));
        Assert.Equal(source, doc.Svg); Assert.Same(mesh, doc.Mesh); Assert.True(doc.CanRedo);
        doc.Redo(); Assert.Equal(new[] { "circle" }, doc.Layers);
    }

    [Fact]
    public void EmptySourceIsEditableButNotAnExportableAsset()
    {
        var doc = new XyvDocument();
        Assert.False(doc.ApplySource(doc.Svg)); Assert.False(doc.CanUndo);
        doc.ApplySource(Svg(Rect)); var before = doc.Mesh;
        Assert.True(doc.ApplySource(Svg("<title>Empty</title>")));
        Assert.Null(doc.Mesh); Assert.Empty(doc.Layers);
        Assert.Equal(new SvgViewBox(-10, 20, 200, 80), doc.ViewBox);
        Assert.Throws<InvalidDataException>(() => doc.ApplySource("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 10 10' style='bad'/>"));
        Assert.Throws<InvalidOperationException>(() => doc.Export(Stream.Null));
        doc.Undo(); Assert.Same(before, doc.Mesh);
        doc.Redo(); doc.AddCircle(50, 50, 10); Assert.NotNull(doc.Mesh);
    }
    [Fact]
    public void FormattingOnlyChangesKeepDocumentAndRedoAfterOpen()
    {
        var doc = new XyvDocument();
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(Svg("\n  " + Rect + "\n")));
        doc.Open(stream);
        doc.AddCircle(50, 50, 10); doc.Undo();
        var mesh = doc.Mesh; string source = doc.Svg;
        Assert.False(doc.ApplySource(Svg("\n    " + Rect + "\n")));
        Assert.False(doc.ApplySource(source));
        Assert.Same(mesh, doc.Mesh); Assert.Equal(source, doc.Svg);
        Assert.False(doc.CanUndo); Assert.True(doc.CanRedo);
        doc.Redo(); Assert.Equal(new[] { "rect", "circle" }, doc.Layers);
    }
}