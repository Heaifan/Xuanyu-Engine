using Xunit;
using XuanYu.Editor.Xya;

namespace XuanYu.Integration.Tests;

public sealed class test_XYA030XysResourceKind
{
    [Theory]
    [InlineData("health.xys")]
    [InlineData("health.XYS")]
    public void RecognizesIndependentAsset(string name)
    {
        var kind = ProjectResourceTypes.Classify(name, false);
        Assert.Equal(ProjectResourceKind.XysAsset, kind);
        Assert.True(ProjectResourceTypes.CanRegister(kind));
        Assert.Equal("XYS 独立资产", ProjectResourceTypes.Label(kind));
    }

    [Fact]
    public void PreservesLegacyJsonAndDirectory()
    {
        Assert.Equal(ProjectResourceKind.Json, ProjectResourceTypes.Classify("entities.json", false));
        Assert.Equal(ProjectResourceKind.Directory, ProjectResourceTypes.Classify("folder.xys", true));
    }
}