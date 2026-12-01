using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYVA4Canvas
{
    [Theory]
    [InlineData(SymbolDocumentKind.None)]
    [InlineData(SymbolDocumentKind.Primitive)]
    [InlineData(SymbolDocumentKind.Composite)]
    public void NewAuthoringPagesUseA4Landscape(SymbolDocumentKind kind)
    {
        var doc=kind==SymbolDocumentKind.None?XyvDocument.CreateBlank():XyvDocument.CreateSymbol(kind);
        Assert.Equal(297d,(double)doc.ViewBox.Width); Assert.Equal(210d,(double)doc.ViewBox.Height);
        Assert.Equal(kind,doc.SymbolKind); Assert.False(doc.CanUndo); Assert.Empty(doc.Layers);
        doc.AddRectangle(10,10,20,30); var rect=System.Xml.Linq.XElement.Parse(doc.Svg).Elements().Single().ToString();
        Assert.True(doc.SetCanvasSize(0,0,210,297));
        Assert.Equal(210d,(double)doc.ViewBox.Width); Assert.Equal(297d,(double)doc.ViewBox.Height);
        Assert.Equal(rect,System.Xml.Linq.XElement.Parse(doc.Svg).Elements().Single().ToString()); doc.Undo();
        Assert.Equal(297d,(double)doc.ViewBox.Width); Assert.Equal(210d,(double)doc.ViewBox.Height);
    }
    [Fact]
    public void OpeningExistingSvgRetainsItsViewBox()
    {
        var doc=XyvDocument.CreateBlank();
        using var source=new MemoryStream(System.Text.Encoding.UTF8.GetBytes("<svg xmlns='http://www.w3.org/2000/svg' viewBox='-60 -39 120 78'><rect x='-57' y='-35' width='114' height='70'/></svg>"));
        doc.Open(source);
        Assert.Equal(-60d,(double)doc.ViewBox.X); Assert.Equal(-39d,(double)doc.ViewBox.Y);
        Assert.Equal(120d,(double)doc.ViewBox.Width); Assert.Equal(78d,(double)doc.ViewBox.Height);
        Assert.False(doc.CanUndo);
    }
}