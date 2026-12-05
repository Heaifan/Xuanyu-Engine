using Xunit;
using XuanYu.Editor.Xys;

namespace XuanYu.Integration.Tests;

public sealed class test_XYS01BCImport
{
    private const string Partial = """
        {"format":"XYS","version":"0.2.0","properties":[{"id":"property.a","default":9}]}
        """;
    [Fact]
    public void MergeIsPreviewedThenAppliedAsOneUndo()
    {
        var doc = new XysEditDocument(); doc.Open(test_XYS01BCDocument.Source);
        var preview = doc.PrepareImport(Partial, XysImportMode.Merge);
        Assert.Contains(preview.Changes, v => v.Contains("properties/property.a"));
        Assert.Equal(1d, doc.Package.Components["cmp.data"].Fields["property.a"].DefaultValue);
        Assert.True(doc.ApplyImport(preview)); Assert.Equal(9d, doc.Package.Components["cmp.data"].Fields["property.a"].DefaultValue);
        Assert.True(doc.Package.Components["cmp.data"].Fields.ContainsKey("property.b"));
        Assert.True(doc.Undo()); Assert.False(doc.CanUndo);
    }
    [Fact]
    public void ReplaceRemovesOnlyOmittedReferencesOfSpecifiedResource()
    {
        var doc = new XysEditDocument(); doc.Open(test_XYS01BCDocument.Source);
        const string json = """
            {"format":"XYS","version":"0.2.0","components":[{"id":"cmp.data","name":"数据","properties":[{"ref":"property.a","default":7}]}]}
            """;
        var preview = doc.PrepareImport(json, XysImportMode.Replace);
        Assert.Contains(preview.Changes, v => v.Contains("components/cmp.data"));
        Assert.True(doc.ApplyImport(preview)); Assert.Single(doc.Package.Components["cmp.data"].Fields);
        Assert.Equal(7d, doc.Package.Components["cmp.data"].Fields["property.a"].DefaultValue);
        Assert.Equal(2, doc.Package.Properties.Count); Assert.Single(doc.Package.Templates);
    }
    [Fact]
    public void CollisionAndStalePreviewAreRejected()
    {
        var doc = new XysEditDocument(); doc.Open(test_XYS01BCDocument.Source);
        Assert.Throws<InvalidDataException>(() => doc.PrepareImport(Partial, XysImportMode.Create));
        var preview = doc.PrepareImport(Partial, XysImportMode.Merge);
        doc.Edit(root => XysResourceEdits.Resource(root, "components", "cmp.data")["name"] = "新名称");
        Assert.Throws<InvalidOperationException>(() => doc.ApplyImport(preview));
    }

    [Fact]
    public void RepeatedPreviewsAndInvalidDraftDoNotChangeDocumentUntilApply()
    {
        var doc = new XysEditDocument(); doc.Open(test_XYS01BCDocument.Source);
        string original = doc.Source;
        var first = doc.PrepareImport(Partial, XysImportMode.Merge);
        Assert.NotEmpty(first.Changes);
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => doc.PrepareImport("{", XysImportMode.Merge));
        Assert.Throws<InvalidDataException>(() => doc.PrepareImport(Partial, XysImportMode.Create));
        const string final = """
            {"format":"XYS","version":"0.2.0","properties":[{"id":"property.a","default":12}]}
            """;
        var latest = doc.PrepareImport(final, XysImportMode.Merge);
        Assert.Equal(original, doc.Source);
        Assert.False(doc.CanUndo);
        Assert.True(doc.ApplyImport(latest));
        Assert.Equal(12d, doc.Package.Components["cmp.data"].Fields["property.a"].DefaultValue);
        Assert.True(doc.Undo()); Assert.Equal(original, doc.Source); Assert.False(doc.CanUndo);
    }
}