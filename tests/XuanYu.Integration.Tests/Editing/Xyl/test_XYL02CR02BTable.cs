using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02CR02BTable
{
    [Fact]
    public void TableChangesUseExistingSourceAndHistory()
    {
        var document = new XylEditDocument(); document.Reset(XylEditDocument.Decay());
        string before = document.Source;
        Assert.True(document.ApplyTable("Decay", "table", [new("a", "100"), new("k", "0.3"), new("t", "0")],
            [new("y", "a*exp(-k*t)", "m")]));
        string after = document.Source;
        Assert.Equal(100d, XylModelJson.Deserialize(after).Evaluate()["y"].AsNumber());
        Assert.True(document.Undo()); Assert.Equal(before, document.Source);
        Assert.True(document.Redo()); Assert.Equal(after, document.Source);
    }
    [Fact]
    public void BooleanAndMetadataRoundTrip()
    {
        var document = new XylEditDocument();
        Assert.True(document.ApplyTable("Gate", "description", [new("enabled", "true", "", "flag"), new("x", "2.5", "m")],
            [new("y", "if(enabled,x,0)", "m"), new("active", "enabled", IsBooleanOutput: true)]));
        var restored = XylModelJson.Deserialize(document.Source);
        Assert.Equal("flag", restored.Definition.Parameters[0].Description);
        Assert.Equal("m", restored.Definition.Parameters[1].Unit);
        Assert.Equal(2.5d, restored.Evaluate()["y"].AsNumber()); Assert.True(restored.Evaluate()["active"].AsBoolean());
    }
    [Theory]
    [InlineData("")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    public void InvalidTableValueDoesNotCommit(string value)
    {
        var document = new XylEditDocument(); string before = document.Source;
        Assert.Throws<FormatException>(() => document.ApplyTable("Bad", "", [new("x", value)], [new("y", "x")]));
        Assert.Equal(before, document.Source); Assert.False(document.Undo());
    }
    [Fact]
    public void DuplicateNameAndInvalidFormulaLeaveModelUnchanged()
    {
        var document = new XylEditDocument(); string before = document.Source;
        Assert.Throws<XylModelException>(() => document.ApplyTable("Bad", "", [new("x", "1"), new("x", "2")], [new("y", "x")]));
        Assert.Throws<XylModelException>(() => document.ApplyTable("Bad", "", [], [new("y", "1+")]));
        Assert.Equal(before, document.Source); Assert.False(document.Undo());
    }
}