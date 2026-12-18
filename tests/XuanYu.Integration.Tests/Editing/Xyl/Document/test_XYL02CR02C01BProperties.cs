using XuanYu.Editor.Source;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02CR02C01BProperties
{
    [Fact]
    public void TypeAndUnitChangesRoundTripExistingModelProtocol()
    {
        var doc = new XylEditDocument();
        doc.ApplyTable("类型测试", "", [new("flag", "true", "", ""), new("x", "4", "m/s²", "")],
            [new("y", "if(flag, sqrt(x), 0)", "自定义单位", "")]);
        Assert.True(doc.Model.Definition.Parameters[0].DefaultValue.AsBoolean());
        Assert.Equal(2d, doc.Model.Evaluate()["y"].AsNumber());
        var copy = new XylEditDocument(); copy.ApplySource(doc.Source);
        Assert.Equal("m/s²", copy.Model.Definition.Parameters[1].Unit);
        Assert.Equal("自定义单位", copy.Model.Definition.Outputs[0].Unit);
        var key = new XylModelSourceSelection("parameters", "flag", "defaultValue");
        Assert.Equal("true", key.Find(new JsonSourceIndex(copy.Source))!.Scalar);
        doc.ApplyTable("类型测试", "", [new("flag", "0", "", "")], [new("y", "flag + 1", "", "")]);
        Assert.False(doc.Model.Definition.Parameters[0].DefaultValue.IsBoolean);
        Assert.Equal(1d, doc.Model.Evaluate()["y"].AsNumber());
        Assert.True(doc.Undo()); Assert.True(doc.Model.Definition.Parameters[0].DefaultValue.IsBoolean);
    }
}