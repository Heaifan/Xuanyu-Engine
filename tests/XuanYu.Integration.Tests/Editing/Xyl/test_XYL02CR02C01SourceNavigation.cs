using XuanYu.Editor.Source;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02CR02C01SourceNavigation
{
    [Fact]
    public void ParameterAndOutputFieldsResolveExactRanges()
    {
        var doc = new XylEditDocument(); doc.Reset(XylEditDocument.Decay());
        var index = new JsonSourceIndex(doc.Source);
        var input = new XylModelSourceSelection("parameters", "k", "defaultValue");
        var output = new XylModelSourceSelection("outputs", "y", "expression");
        var a = Assert.IsType<JsonSourceRange>(input.Find(index));
        var b = Assert.IsType<JsonSourceRange>(output.Find(index));
        Assert.Equal("0.3", a.Scalar); Assert.Equal("a * exp(-k * t)", b.Scalar);
        Assert.Equal(input, XylModelSourceSelection.At(index, a.Start + 2));
        Assert.Equal(output, XylModelSourceSelection.At(index, b.Start + 2));
    }
    [Fact]
    public void UnicodeMetadataAndRepeatedFieldNamesUsePathNotTextSearch()
    {
        var doc = new XylEditDocument(); doc.Reset(XylEditDocument.Decay());
        doc.ApplyTable("中文模型", "描述", [new("a", "10", "米", "中文"), new("t", "5", "秒", "中文")],
            [new("y", "a*t", "米秒", "中文")]);
        var index = new JsonSourceIndex(doc.Source);
        var key = new XylModelSourceSelection("parameters", "t", "description");
        var range = Assert.IsType<JsonSourceRange>(key.Find(index));
        Assert.Equal("中文", range.Scalar); Assert.Equal(key, XylModelSourceSelection.At(index, range.Start + 2));
        var root = XylModelSourceSelection.Root("name");
        Assert.Equal(root, XylModelSourceSelection.At(index, root.Find(index)!.Start + 2));
    }
    [Fact]
    public void ReorderAndReformatResolveByIdentifier()
    {
        var doc = new XylEditDocument(); doc.Reset(XylEditDocument.Decay());
        var before = new JsonSourceIndex(doc.Source);
        var key = new XylModelSourceSelection("parameters", "t", "defaultValue");
        Assert.Equal("2", key.Find(before)!.Path[1]);
        var model = doc.Model.Definition;
        doc.ApplyDefinition(new(model.Name, model.Parameters.Reverse().ToArray(), model.Outputs.ToArray(), model.Description));
        var after = new JsonSourceIndex(doc.Source);
        var range = Assert.IsType<JsonSourceRange>(key.Find(after));
        Assert.Equal("0", range.Path[1]); Assert.Equal(key, XylModelSourceSelection.At(after, range.Start + 1));
    }
    [Fact]
    public void RemovedOrRenamedItemDoesNotResolveToAnotherRow()
    {
        var doc = new XylEditDocument(); doc.Reset(XylEditDocument.Decay());
        var key = new XylModelSourceSelection("parameters", "t", "name");
        doc.Reset(XylEditDocument.Blank());
        Assert.Null(key.Find(new JsonSourceIndex(doc.Source)));
    }
    [Fact]
    public void RowAnchorAndNodeMatchSameItem()
    {
        var doc = new XylEditDocument(); doc.Reset(XylEditDocument.Decay());
        var index = new JsonSourceIndex(doc.Source);
        var row = index.Find("parameters", "0")!;
        var selected = XylModelSourceSelection.At(index, row.Start);
        Assert.Equal(new XylModelSourceSelection("parameters", "a", "name"), selected);
        Assert.True(new XylModelSourceSelection("parameters", "a", "unit").SameItem(selected));
        Assert.False(new XylModelSourceSelection("outputs", "a", "name").SameItem(selected));
    }
}