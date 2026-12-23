using XuanYu.Editor.Xya;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA030XysAssetFiles
{
    [Theory]
    [InlineData("valueType", "type.test", ProjectAssetKind.XysValueType)]
    [InlineData("property", "property.test", ProjectAssetKind.XysProperty)]
    [InlineData("component", "cmp.test", ProjectAssetKind.XysComponent)]
    [InlineData("template", "tpl.test", ProjectAssetKind.XysTemplate)]
    public void CreatesReadsAndUpdates(string kind, string id, ProjectAssetKind expected)
    {
        using var temp = new TestAssetProject();
        var context = new ProjectContext();
        context.Create(temp.Root, "测试");
        var resources = context.Resources!;
        string folder = resources.CreateDirectory(temp.Root, "业务");
        string path = resources.CreateXysAsset(folder, "资产", Document(kind, id, "初始"));
        Assert.Equal(Path.Combine(folder, "资产.xys"), path);
        Guid identity = Assert.IsType<Guid>(resources.ReadIdentity(path));
        Assert.Equal(expected, resources.ResolveAsset(identity)!.Kind);
        Assert.Equal(id, resources.ReadXysAsset(path).Id);
        string sidecar = File.ReadAllText(path + ".asset-id");
        Assert.Equal(path, resources.UpdateXysAsset(identity, Document(kind, id, "修改")));
        Assert.Equal("修改", resources.ReadXysAsset(path).Definition.GetProperty("name").GetString());
        Assert.Equal(sidecar, File.ReadAllText(path + ".asset-id"));
    }

    [Fact]
    public void RejectsOverwriteAndIdentityChange()
    {
        using var temp = new TestAssetProject();
        var context = new ProjectContext();
        context.Create(temp.Root, "测试");
        var resources = context.Resources!;
        var document = Document("property", "property.test", "初始");
        string path = resources.CreateXysAsset(temp.Root, "资产.xys", document);
        Guid identity = resources.ReadIdentity(path)!.Value;
        string original = File.ReadAllText(path);
        Assert.Throws<IOException>(() => resources.CreateXysAsset(temp.Root, "资产", document));
        Assert.Throws<InvalidOperationException>(() => resources.UpdateXysAsset(identity,
            Document("property", "property.other", "修改")));
        Assert.Throws<InvalidOperationException>(() => resources.UpdateXysAsset(Guid.NewGuid(), document));
        Assert.Equal(original, File.ReadAllText(path));
        string ordinary = Path.Combine(temp.Root, "ordinary.json");
        File.WriteAllText(ordinary, "{}");
        Assert.Throws<ArgumentException>(() => resources.ReadXysAsset(ordinary));
        Assert.Throws<ArgumentException>(() => resources.UpdateXysAsset(resources.Register(ordinary), document));
    }

    [Fact]
    public void EditDocumentSaveTracksIdentityAndFailure()
    {
        using var temp = new TestAssetProject();
        var context = new ProjectContext();
        context.Create(temp.Root, "测试");
        var resources = context.Resources!;
        string path = resources.CreateXysAsset(temp.Root, "资产", Document("property", "property.test", "初始"));
        var (id, doc) = resources.OpenXysAsset(path);
        Assert.Equal(resources.ReadIdentity(path), id);
        doc.Edit(d => d["name"] = "修改");
        Assert.Throws<InvalidOperationException>(() => resources.SaveXysAsset(Guid.NewGuid(), doc));
        Assert.True(doc.IsDirty);
        Assert.Equal("初始", resources.ReadXysAsset(path).Definition.GetProperty("name").GetString());
        Assert.Equal(path, resources.SaveXysAsset(id, doc));
        Assert.False(doc.IsDirty);
        var reopened = resources.OpenXysAsset(path);
        Assert.Equal(id, reopened.Id);
        Assert.Equal("修改", reopened.Document.Asset.Definition.GetProperty("name").GetString());
        Assert.True(doc.Undo());
        Assert.True(doc.IsDirty);
    }

    private static XysAssetDocument Document(string kind, string id, string name) =>
        XysAssetDocument.Parse(System.Text.Json.JsonSerializer.Serialize(new
        {
            format = "XYS", version = "0.3.0", kind, definition = new { id, name }
        }));
}