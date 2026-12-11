using System.Text.Json;
using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYAPreviewR01
{
    [Theory]
    [InlineData("One.xylobj", ProjectPreviewKind.Object)]
    [InlineData("One.xyobj", ProjectPreviewKind.Object)]
    [InlineData("Data.json", ProjectPreviewKind.Json)]
    [InlineData("Default.xyscene", ProjectPreviewKind.Scene)]
    [InlineData("Default.xyscn", ProjectPreviewKind.Scene)]
    [InlineData("Terrain.xymap", ProjectPreviewKind.Terrain)]
    [InlineData("Terrain.XYMAP", ProjectPreviewKind.Terrain)]
    [InlineData("Circle.svg", ProjectPreviewKind.Vector)]
    [InlineData("Preview.png", ProjectPreviewKind.Image)]
    [InlineData("Preview.jpg", ProjectPreviewKind.Image)]
    [InlineData("Preview.jpeg", ProjectPreviewKind.Image)]
    [InlineData("Notes.md", ProjectPreviewKind.Text)]
    [InlineData("Notes.txt", ProjectPreviewKind.Text)]
    [InlineData("Notes.xml", ProjectPreviewKind.Text)]
    [InlineData("Data.hgt", ProjectPreviewKind.Other)]
    [InlineData("Data.bin", ProjectPreviewKind.Other)]
    [InlineData("project.xyproject", ProjectPreviewKind.Manifest)]
    [InlineData("project.xyprj", ProjectPreviewKind.Manifest)]
    public void FileKindRoutesToSupportedPreview(string name, ProjectPreviewKind expected)
    {
        var node = new ProjectFileNode(name, name, false, 0, []);
        Assert.Equal(expected, ProjectPreviewData.Kind(node));
    }

    [Fact]
    public void JsonPreviewFormatsWithoutChangingSourceAndRecognizesXys()
    {
        using var temp = new TestAssetProject();
        string path = Path.Combine(temp.Root, "Package.json");
        const string source = """{"format":"XYS","version":"0.2.0","types":[],"properties":[{}],"components":[],"templates":[]}""";
        File.WriteAllText(path, source);
        var json = ProjectPreviewJson.Read(path);
        Assert.True(json.IsXys); Assert.Equal("0.2.0", json.Field("version"));
        Assert.Equal<int?>(1, json.ArrayCount("properties")); Assert.Equal<int?>(0, json.ArrayCount("templates"));
        Assert.Contains("\n", json.Formatted().Text); Assert.Equal(source, File.ReadAllText(path));
    }

    [Fact]
    public void JsonSummaryUsesActualShapeAndSceneFields()
    {
        using var temp = new TestAssetProject(); string path = Path.Combine(temp.Root, "Default.xyscene");
        File.WriteAllText(path, """{"Version":5,"Entities":[{},{}],"format":"Other"}""");
        var json = ProjectPreviewJson.Read(path);
        Assert.False(json.IsXys); Assert.Equal("5", json.Field("Version"));
        Assert.Equal<int?>(2, json.ArrayCount("Entities")); Assert.Equal<int?>(3, json.TopCount);
        File.WriteAllText(path, "[1,2,3]"); json = ProjectPreviewJson.Read(path);
        Assert.Equal("Array", json.RootType); Assert.Equal<int?>(3, json.TopCount); Assert.False(json.IsXys);
        Assert.Null(json.ArrayCount("Entities"));
        File.WriteAllText(path, "{}"); Assert.Equal<int?>(0, ProjectPreviewJson.Read(path).TopCount);
    }

    [Fact]
    public void InvalidJsonCanStillBeReadAsRawTextWithoutMutation()
    {
        using var temp = new TestAssetProject(); string path = Path.Combine(temp.Root, "Broken.json");
        File.WriteAllText(path, "{invalid");
        Assert.ThrowsAny<JsonException>(() => ProjectPreviewJson.Read(path));
        Assert.Equal("{invalid", ProjectPreviewData.ReadText(path).Text);
        Assert.Equal("{invalid", File.ReadAllText(path));
    }

    [Fact]
    public void PreviewCapsTextAndLargeJsonWithoutRewritingFiles()
    {
        using var temp = new TestAssetProject(); string path = Path.Combine(temp.Root, "Large.json");
        string text = new('a', ProjectPreviewData.TextLimit + 8); File.WriteAllText(path, text);
        var preview = ProjectPreviewData.ReadText(path);
        Assert.True(preview.Truncated); Assert.Equal(ProjectPreviewData.TextLimit, preview.Text.Length);
        Assert.True(ProjectPreviewData.Limit(text).Truncated); Assert.Equal(text, File.ReadAllText(path));
        using (var stream = File.OpenWrite(path)) stream.SetLength(ProjectPreviewData.JsonLimit + 1);
        Assert.Throws<InvalidDataException>(() => ProjectPreviewJson.Read(path));
        Assert.Equal(ProjectPreviewData.JsonLimit + 1, new FileInfo(path).Length);
    }
}