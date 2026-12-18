using System.Xml.Linq;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYAAccessibilityMetadata
{
    private const string Header = "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'";
    private const string Rectangle = "<rect x='20' y='30' width='60' height='40' fill='#80cfff'/>";
    private static XyvDocument Read(string svg)
    {
        var doc = new XyvDocument(); doc.ApplySource(svg); return doc;
    }

    [Fact]
    public void MetadataIsPreservedAndDoesNotChangeMesh()
    {
        var plain = Read(Header + ">" + Rectangle + "</svg>");
        var labeled = Read(Header + " role='img' aria-label='步兵'>" +
            "<g aria-hidden='true'>" + Rectangle + "</g></svg>");
        Assert.True(labeled.HasDrawable);
        Assert.Equal(plain.Mesh!.Vertices.ToArray(), labeled.Mesh!.Vertices.ToArray());
        using var stream = new MemoryStream(); labeled.SaveEditable(stream); stream.Position = 0;
        var reopened = new XyvDocument(); reopened.Open(stream);
        var root = XElement.Parse(reopened.Svg);
        Assert.Equal("img", (string?)root.Attribute("role"));
        Assert.Equal("步兵", (string?)root.Attribute("aria-label"));
        Assert.Equal("true", (string?)root.Elements().Single().Attribute("aria-hidden"));
    }

    [Fact]
    public void RootMetadataDoesNotBlockClipboardAcrossDocuments()
    {
        var source = Read(Header + " role='img' aria-label='步兵'>" + Rectangle + "</svg>");
        var target = Read(Header + " aria-label='目标'>" + Rectangle + "</svg>");
        target.PasteLayers(source.CopyLayers([0]));
        Assert.Equal(2, target.Layers.Count);
        Assert.Equal("目标", (string?)XElement.Parse(target.Svg).Attribute("aria-label"));
    }

    [Fact]
    public void UnsupportedAttributesAreStillRejected()
    {
        Assert.Throws<InvalidDataException>(() => Read(Header + " unsupported='1'>" + Rectangle + "</svg>"));
    }
}