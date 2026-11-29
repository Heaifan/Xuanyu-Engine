using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV01B04Clear
{
    [Fact]
    public void EmptySourceClearsLayersAndCanUndo()
    {
        var d=XyvDocument.ParsePreview("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 240 120'><rect width='30' height='20'/></svg>");
        var original=d.Svg;
        Assert.True(d.ApplySource("  "));
        Assert.Empty(d.Layers); Assert.Null(d.Mesh); Assert.False(d.HasDrawable);
        Assert.Equal(240f,d.ViewBox.Width);
        Assert.False(d.ApplySource(""));
        d.Undo(); Assert.Equal(original,d.Svg); Assert.True(d.HasDrawable);
        d.Redo(); Assert.Empty(d.Layers); Assert.False(d.HasDrawable);
    }

    [Fact]
    public void PreviewPreservesCommittedDocumentAndInvalidSourceDoesNotMutate()
    {
        var d=new XyvDocument(); d.AddCircle(20,20,10);
        var preview=d.CreateSourcePreview("");
        Assert.Empty(preview.Layers); Assert.Single(d.Layers);
        Assert.ThrowsAny<Exception>(()=>d.CreateSourcePreview("<svg"));
        Assert.Single(d.Layers);
        Assert.True(d.ApplyPreview(preview)); Assert.Empty(d.Layers);
        d.Undo(); Assert.Single(d.Layers);
    }
}