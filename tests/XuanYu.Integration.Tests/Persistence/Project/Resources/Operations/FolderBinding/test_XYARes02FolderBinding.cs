using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYARes02FolderBinding
{
    [Fact]
    public void BindingPersistsAndInherits()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string parent = resources.CreateDirectory(temp.Root, "Supply");
        string child = resources.CreateDirectory(parent, "Child");
        Assert.Null(resources.ReadFolderBinding(parent));
        resources.SetFolderBinding(parent, FolderSystem.Xys);
        Assert.Equal(FolderSystem.Xys, resources.ResolveFolderBinding(child));
        resources.SetFolderBinding(child, FolderSystem.Xyl);
        Assert.Equal(FolderSystem.Xyl, resources.ResolveFolderBinding(child));
        resources.SetFolderBinding(child, FolderSystem.Xyr);
        Assert.Equal(FolderSystem.Xyr, resources.ReadFolderBinding(child));
        resources.SetFolderBinding(child, FolderSystem.Xyv);
        context.Close(); context.Open(temp.Root); resources = context.Resources!;
        Assert.Equal(FolderSystem.Xyv, resources.ReadFolderBinding(child));
        Assert.Equal(FolderSystem.Xyv, resources.ResolveFolderBinding(child));
        using var metadata = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(child, ".xyfolder")));
        Assert.Equal("XYV", metadata.RootElement.GetProperty("system").GetString());
        var nodes = resources.RefreshCatalog().Descendants().ToArray();
        Assert.Equal(FolderSystem.Xyv, nodes.Single(n => n.Path == child).ExplicitFolderBinding);
        Assert.DoesNotContain(nodes, n => n.Name == ".xyfolder");
        Assert.False(File.Exists(Path.Combine(child, ".xyfolder.asset-id")));
        resources.SetFolderBinding(child, null);
        Assert.False(File.Exists(Path.Combine(child, ".xyfolder")));
        Assert.Equal(FolderSystem.Xys, resources.ResolveFolderBinding(child));
    }
}