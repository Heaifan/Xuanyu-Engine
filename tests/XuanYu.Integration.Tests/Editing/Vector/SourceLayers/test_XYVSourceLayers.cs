using System.Xml.Linq;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYVSourceLayers
{
    private const string Svg = "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect id='part' x='10' y='10' width='30' height='20' fill='red'/></svg>";

    [Fact]
    public void AppendDoesNotReplaceExistingLayersOrCanvas()
    {
        var doc = XyvDocument.CreateBlank();
        var box = doc.ViewBox;
        int first = doc.AppendSourceLayer(Svg);
        string before = doc.Svg;
        int second = doc.AppendSourceLayer(Svg.Replace("red", "blue"));
        Assert.Equal(0, first); Assert.Equal(1, second); Assert.Equal(box, doc.ViewBox);
        Assert.Equal(2, doc.Layers.Count);
        var root = XElement.Parse(doc.Svg); var ns = root.Name.Namespace;
        Assert.Equal(new[]{"red", "blue"}, root.Descendants(ns + "rect").Select(n => (string?)n.Attribute("fill")).ToArray());
        Assert.Equal(2, root.Descendants(ns + "rect").Attributes("id").Select(a => a.Value).Distinct().Count());
        doc.Undo(); Assert.Equal(before, doc.Svg); doc.Redo(); Assert.Equal(2, doc.Layers.Count);
    }

    [Fact]
    public void TwoImportsRetainIndependentAnimationTargetsAndTiming()
    {
        var doc = XyvDocument.CreateBlank();
        string animated = Svg.Replace("</svg>", "<animate id='move' href='#part' attributeName='x' from='10' to='50' dur='2s' fill='freeze'/></svg>");
        doc.AppendSourceLayer(animated); doc.AppendSourceLayer(animated);
        var playback = doc.CreatePlayback(); Assert.Equal(2, playback.TrackCount); Assert.Empty(playback.Diagnostics);
        var frame = XElement.Parse(playback.EvaluateSvg(1)); var ns = frame.Name.Namespace;
        Assert.All(frame.Descendants(ns+"rect"), node => Assert.Equal("30", (string?)node.Attribute("x")));
        Assert.Equal(2, frame.Descendants(ns+"rect").Count());
    }

    [Fact]
    public void InvalidDraftAndCompositeDoNotModifyDocument()
    {
        var doc = XyvDocument.CreateBlank(); doc.AppendSourceLayer(Svg); string before = doc.Svg;
        Assert.ThrowsAny<Exception>(() => doc.AppendSourceLayer("<svg>")); Assert.Equal(before, doc.Svg);
        var combo = XyvDocument.CreateSymbol(SymbolDocumentKind.Composite); string original = combo.Svg;
        Assert.Throws<InvalidOperationException>(() => combo.AppendSourceLayer(Svg)); Assert.Equal(original, combo.Svg);
    }
}