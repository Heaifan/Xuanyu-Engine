using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYARes02FolderBindingCopy
{
    [Fact]
    public void CopyPreservesExplicitBindingsAndReevaluatesInheritance()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string origin = resources.CreateDirectory(temp.Root, "Origin");
        string destination = resources.CreateDirectory(temp.Root, "Destination");
        resources.SetFolderBinding(origin, FolderSystem.Xys);
        resources.SetFolderBinding(destination, FolderSystem.Xyl);
        string source = resources.CreateDirectory(origin, "Source");
        string child = resources.CreateDirectory(source, "Child");
        resources.SetFolderBinding(child, FolderSystem.Xyr);
        string copy = resources.Copy(source, destination);
        string copiedChild = Path.Combine(copy, "Child");
        Assert.Null(resources.ReadFolderBinding(copy));
        Assert.Equal(FolderSystem.Xyl, resources.ResolveFolderBinding(copy));
        Assert.Equal(FolderSystem.Xyr, resources.ReadFolderBinding(copiedChild));
        Assert.Equal(FolderSystem.Xys, resources.ResolveFolderBinding(source));
        Assert.False(File.Exists(Path.Combine(copiedChild, ".xyfolder.asset-id")));
        resources.Delete(copy);
        Assert.False(Directory.Exists(copy));
        Assert.Equal(FolderSystem.Xyr, resources.ReadFolderBinding(child));
    }

    [Fact]
    public void ExportAndImportPreserveRootAndNestedBindings()
    {
        using var temp = new TestAssetProject();
        using var external = new TestAssetProject();
        var context = new ProjectContext();
        context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string source = resources.CreateDirectory(temp.Root, "Source");
        string child = resources.CreateDirectory(source, "Child");
        resources.SetFolderBinding(source, FolderSystem.Xys);
        resources.SetFolderBinding(child, FolderSystem.Xyr);
        string exported = resources.Export(source, external.Root);
        Assert.True(File.Exists(Path.Combine(exported, ".xyfolder")));
        string destination = resources.CreateDirectory(temp.Root, "Imported");
        string imported = resources.ImportDirectory(exported, destination);
        Assert.Equal(FolderSystem.Xys, resources.ReadFolderBinding(imported));
        Assert.Equal(FolderSystem.Xyr, resources.ReadFolderBinding(Path.Combine(imported, "Child")));
        Assert.Empty(Directory.GetFiles(imported, ".xyfolder.asset-id", SearchOption.AllDirectories));
        resources.Delete(imported);
        Assert.False(Directory.Exists(imported));
        Assert.True(Directory.Exists(exported));
        Assert.Equal(FolderSystem.Xys, resources.ReadFolderBinding(source));
    }
}
