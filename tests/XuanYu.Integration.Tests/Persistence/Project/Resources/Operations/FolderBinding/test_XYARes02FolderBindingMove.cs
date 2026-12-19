using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYARes02FolderBindingMove
{
    [Fact]
    public void RenameAndMovePreserveExplicitBindings()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string parent = resources.CreateDirectory(temp.Root, "Supply");
        string child = resources.CreateDirectory(parent, "Child");
        string destination = resources.CreateDirectory(temp.Root, "Destination");
        resources.SetFolderBinding(parent, FolderSystem.Xys);
        resources.SetFolderBinding(child, FolderSystem.Xyl);
        resources.SetFolderBinding(destination, FolderSystem.Xyr);
        parent = resources.Rename(parent, "Renamed");
        Assert.Equal(FolderSystem.Xys, resources.ReadFolderBinding(parent));
        parent = resources.Move(parent, destination);
        child = Path.Combine(parent, "Child");
        Assert.Equal(FolderSystem.Xys, resources.ResolveFolderBinding(parent));
        Assert.Equal(FolderSystem.Xyl, resources.ResolveFolderBinding(child));
        Assert.False(File.Exists(Path.Combine(parent, ".xyfolder.asset-id")));
        Assert.False(File.Exists(Path.Combine(child, ".xyfolder.asset-id")));
        context.Close(); context.Open(temp.Root); resources = context.Resources!;
        Assert.Equal(FolderSystem.Xyl, resources.ReadFolderBinding(child));
    }

    [Fact]
    public void MovingUnboundFolderReevaluatesInheritance()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string left = resources.CreateDirectory(temp.Root, "Left");
        string right = resources.CreateDirectory(temp.Root, "Right");
        resources.SetFolderBinding(left, FolderSystem.Xys);
        resources.SetFolderBinding(right, FolderSystem.Xyr);
        string child = resources.CreateDirectory(left, "Child");
        Assert.Equal(FolderSystem.Xys, resources.ResolveFolderBinding(child));
        child = resources.Move(child, right);
        Assert.Null(resources.ReadFolderBinding(child));
        Assert.Equal(FolderSystem.Xyr, resources.ResolveFolderBinding(child));
    }
}
