using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV02A02
{
    private const string Source = """
        <svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" viewBox="0 0 100 100">
          <rect id="body" x="10" y="10" width="20" height="20" fill="#008000">
            <animate attributeName="opacity" values="1;0;1" dur="500ms" begin="0.2s" keyTimes="0;0.5;1" repeatCount="indefinite"/>
            <animateTransform attributeName="transform" type="translate" from="0 0" to="10 0" dur="2s"/>
            <animateMotion dur="1s" path="M 0 0 L 20 0"/>
            <animateColor attributeName="fill" from="#008000" to="#ff0000" dur="1s"/>
          </rect>
          <set xlink:href="#body" attributeName="opacity" to="0.5" begin="2s" dur="1s"/>
        </svg>
        """;

    [Fact]
    public void RecognizesNativeDeclarationsAndRetainsBaseGeometry()
    {
        var doc = XyvDocument.ParsePreview(Source);
        Assert.Equal(new[] { "rect" }, doc.Layers);
        Assert.NotNull(doc.Mesh);
        Assert.Equal(new[] { "animate", "animateTransform", "animateMotion", "animateColor", "set" },
            doc.Animations.Select(a => a.Kind).ToArray());
        Assert.All(doc.Animations, a => { Assert.True(a.HasTarget); Assert.Equal("body", a.TargetId); });
        var track = doc.Animations[0];
        Assert.Equal("opacity", track.AttributeName);
        Assert.Equal<double?>(0.5, track.DurationSeconds);
        Assert.Equal("0.2s", track.Begin);
        Assert.Equal(new[] { "1", "0", "1" }, track.Values);
        Assert.Equal("0;0.5;1", track.Attributes["keyTimes"]);
        Assert.Equal("indefinite", track.Attributes["repeatCount"]);
        Assert.Equal("translate", doc.Animations[1].Attributes["type"]);
        Assert.Equal("paced", doc.Animations[2].CalcMode);
        Assert.Equal("discrete", doc.Animations[4].CalcMode);
        Assert.Equal(0, doc.PickLayer(new(20, 20)));
    }

    [Fact]
    public void ExportAndHistoryKeepAnimationDeclarations()
    {
        var doc = XyvDocument.ParsePreview(Source);
        string original = doc.Svg;
        doc.ApplySource(Source.Replace("500ms", "3s", StringComparison.Ordinal));
        Assert.Equal<double?>(3, doc.Animations[0].DurationSeconds);
        doc.Undo(); Assert.Equal(original, doc.Svg);
        Assert.Equal<double?>(0.5, doc.Animations[0].DurationSeconds);
        doc.Redo(); Assert.Equal<double?>(3, doc.Animations[0].DurationSeconds);
        using var stream = new MemoryStream();
        doc.Export(stream); stream.Position = 0;
        var reopened = new XyvDocument(); reopened.Open(stream);
        Assert.Equal(doc.Svg, reopened.Svg);
        Assert.Equal(5, reopened.Animations.Count);
        Assert.False(reopened.CanUndo);
    }

    [Fact]
    public void UnresolvedTargetAndDeferredTimingRemainInSource()
    {
        var doc = XyvDocument.ParsePreview(Source.Replace("#body", "#missing", StringComparison.Ordinal)
            .Replace("500ms", "indefinite", StringComparison.Ordinal));
        Assert.False(doc.Animations[4].HasTarget);
        Assert.Null(doc.Animations[0].DurationSeconds);
        Assert.Equal("indefinite", doc.Animations[0].Duration);
        Assert.Contains("#missing", doc.Svg);
    }

    [Theory]
    [InlineData("<style>@keyframes move { from {opacity:0} to {opacity:1} }</style>", "CSS")]
    [InlineData("<script>void 0;</script>", "JavaScript")]
    public void DeferredContentDoesNotReplaceValidDocument(string content, string message)
    {
        var doc = XyvDocument.ParsePreview(Source);
        string original = doc.Svg;
        var error = Assert.Throws<InvalidDataException>(() => doc.ApplySource(Source.Replace("</svg>", content + "</svg>", StringComparison.Ordinal)));
        Assert.Contains(message, error.Message);
        Assert.Equal(original, doc.Svg);
        Assert.False(doc.CanUndo);
    }
}