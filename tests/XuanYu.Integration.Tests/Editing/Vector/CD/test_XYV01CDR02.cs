using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV01CDR02
{
    [Fact]
    public void PagesKeepIndependentDocumentsAndUndoHistory()
    {
        var first=new XyvDocument(); first.AddRectangle(10,10,20,20);
        var book=new XyvPageBook(first); var page=book.Current;
        var second=new XyvDocument(); book.Add(second); second.AddCircle(50,50,10);
        book.Rename("炮塔"); Assert.Equal("炮塔",book.Current.Name);
        book.Select(page); Assert.Equal(new[]{"rect"},book.Current.Document.Layers);
        first.Undo(); Assert.Empty(first.Layers); Assert.Single(second.Layers);
        book.RemoveCurrent(); Assert.Same(second,book.Current.Document);
        Assert.Throws<InvalidOperationException>(book.RemoveCurrent);
    }
    [Fact]
    public void SourceLocationUsesIdentityInsteadOfRepeatedElementName()
    {
        var a=Guid.NewGuid(); var b=Guid.NewGuid();
        string svg=$"""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100">
              <g>
                <rect data-xyv-id="{a:N}" width="10" height="10"/>
                <rect data-xyv-id="{b:N}" width="20" height="20"/>
              </g>
            </svg>
            """;
        var doc=new XyvDocument(); doc.ApplySource(svg);
        string source=doc.FormattedSource;
        var lines=XyvSourceIndex.Lines(source);
        Assert.NotEqual(lines[a],lines[b]);
        Assert.Contains(a.ToString("N"),source.Split('\n')[lines[a]-1]);
        Assert.Contains(b.ToString("N"),source.Split('\n')[lines[b]-1]);
        Assert.False(doc.ApplySource(source));
    }
}