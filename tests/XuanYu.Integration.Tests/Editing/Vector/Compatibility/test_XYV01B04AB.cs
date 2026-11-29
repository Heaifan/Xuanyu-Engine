using System.Numerics;
using XuanYu.Editor.Xyv;
using XuanYu.Render;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV01B04AB
{
    private static string Svg(string inner) => $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'>{inner}</svg>";

    [Fact]
    public void DefinitionsAreNotLayersAndUsesAreIndependent()
    {
        var doc = XyvDocument.ParsePreview(Svg("<defs><rect id='part' width='10' height='20'/></defs><use href='#part' x='10'/><use href='#part' x='50'/>"));
        Assert.Equal(new[] { "use", "use" }, doc.Layers);
        Assert.Equal(0, doc.PickLayer(new(15, 10))); Assert.Equal(1, doc.PickLayer(new(55, 10)));
        var before = doc.LayerBounds(1); doc.Translate(0, 10, 0);
        Assert.Equal(before, doc.LayerBounds(1)); Assert.Equal(0, doc.PickLayer(new(25, 10)));
        Assert.Contains("id=\"part\"", doc.Svg);
    }

    [Fact]
    public void LinearGradientUsesSharedMeshAndDistinctColors()
    {
        var doc = XyvDocument.ParsePreview(Svg("<defs><linearGradient id='shade'><stop offset='0' stop-color='#ff0000'/><stop offset='1' stop-color='#0000ff'/></linearGradient></defs><rect width='100' height='100' fill='url(#shade)'/>"));
        var mesh = doc.Mesh!; float[] v = mesh.Vertices.ToArray();
        Assert.Contains(Enumerable.Range(0, mesh.VertexCount), i => v[i*7+3] > .8f);
        Assert.Contains(Enumerable.Range(0, mesh.VertexCount), i => v[i*7+5] > .8f);
        using var output = new MemoryStream(); doc.Export(output); output.Position = 0;
        Assert.Equal(v, SvgMeshReader.Read("test", output).Vertices.ToArray());
    }

    [Fact]
    public void RadialGradientAndInlineStyleHaveActualColorAndAlpha()
    {
        var doc = XyvDocument.ParsePreview(Svg("<defs><radialGradient id='r'><stop offset='0' stop-color='white'/><stop offset='1' stop-color='black'/></radialGradient></defs><rect width='100' height='100' fill='red' style='fill:url(#r);fill-opacity:0.5'/>"));
        var v = doc.Mesh!.Vertices.ToArray();
        Assert.Contains(Enumerable.Range(0, doc.Mesh!.VertexCount), i => v[i*7+3] > .8f);
        Assert.Contains(Enumerable.Range(0, doc.Mesh!.VertexCount), i => v[i*7+3] < .2f);
        Assert.All(Enumerable.Range(0, doc.Mesh!.VertexCount), i => Assert.Equal(.5f, v[i*7+6]));
    }

    [Fact]
    public void StrokeOpacityIsIndependentAndLeafOpacityIsApplied()
    {
        var doc = XyvDocument.ParsePreview(Svg("<line x1='10' y1='10' x2='90' y2='10' stroke='red' stroke-width='2' stroke-opacity='0.5' opacity='0.5'/>"));
        var v = doc.Mesh!.Vertices.ToArray();
        Assert.All(Enumerable.Range(0, doc.Mesh!.VertexCount), i => Assert.Equal(.25f, v[i*7+6]));
    }

    [Fact]
    public void VisualPaintOverridesInlinePaintWithoutRemovingOtherStyle()
    {
        var doc = XyvDocument.ParsePreview(Svg("<rect width='20' height='20' style='fill:red;fill-opacity:.5'/>"));
        doc.SetPaint(0, "blue", "none", 0);
        var v = doc.Mesh!.Vertices.ToArray();
        Assert.All(Enumerable.Range(0, doc.Mesh!.VertexCount), i =>
        { Assert.Equal(1f, v[i*7+5]); Assert.Equal(.5f, v[i*7+6]); });
        Assert.Contains("fill-opacity:.5", doc.Svg);
    }

    [Fact]
    public void UnsupportedCompositeAndCyclicUseKeepDocument()
    {
        var doc = new XyvDocument(); doc.AddRectangle(10,10,20,20); var before = doc.Mesh;
        Assert.Throws<InvalidDataException>(() => doc.ApplySource(Svg("<g opacity='.5'><rect width='20' height='20'/></g>")));
        Assert.Throws<InvalidDataException>(() => doc.ApplySource(Svg("<defs><g id='loop'><use href='#loop'/></g></defs><use href='#loop'/>")));
        Assert.Throws<InvalidDataException>(() => doc.ApplySource(Svg("<rect width='20' height='20' filter='url(#f)'/>")));
        Assert.Same(before, doc.Mesh);
    }

    [Fact]
    public void FormattedSourceContainsTransformAndLayerThumbnailsAreCentered()
    {
        var doc = new XyvDocument(); doc.AddRectangle(20,10,40,20); doc.AddCircle(90,90,4);
        doc.TransformLayer(0, Matrix3x2.CreateTranslation(5, 2));
        string text = doc.FormattedSource;
        Assert.Contains("transform=\"matrix(", text); Assert.Contains("\n", text);
        Assert.False(doc.ApplySource(text));
        var thumbnail = doc.LayerThumbnail(0)!; var v = thumbnail.Vertices.ToArray();
        float[] xs = Enumerable.Range(0, thumbnail.VertexCount).Select(i => v[i*7]).ToArray();
        Assert.Equal(-.5f, xs.Min(), 4); Assert.Equal(.5f, xs.Max(), 4);
    }
}