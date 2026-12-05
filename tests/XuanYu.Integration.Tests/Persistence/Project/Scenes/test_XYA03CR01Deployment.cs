using System.Security.Cryptography;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA03CR01Deployment
{
    private const string Source = """
        {"format":"XYS","version":"0.2.0","types":[],"properties":[],"components":[],"templates":[
        {"id":"tpl.item","name":"成员","components":[]},
        {"id":"tpl.group","name":"测试组","components":[],"members":[
        {"id":"a","name":"甲","template":"tpl.item"},{"id":"b","name":"乙","template":"tpl.item"}]}]}
        """;

    [Fact]
    public void SavedPackagesDeployDirectlyAndRemainUnchangedAfterProjectSwitch()
    {
        using var first = new TestAssetProject(); using var second = new TestAssetProject();
        var wb = new Workbench();
        wb.CreateProject(first.Root, "First", r => r.AppendStarterResources(null));
        var resources = wb.Project.Resources!;
        var document = new XysEditDocument(); document.Open(Source);
        string path = resources.CreateEntityPackage("Group", document);
        document.Open(Source.Replace("测试组", "另一个组"));
        string other = resources.CreateEntityPackage("Other", document);
        string[] hashes = [Hash(path), Hash(path + ".asset-id"), Hash(other), Hash(other + ".asset-id")];
        var group = resources.ReadEntityPackage(path);
        Assert.Equal("测试组", group.Templates["tpl.group"].Name);
        Assert.Equal("另一个组", resources.ReadEntityPackage(other).Templates["tpl.group"].Name);
        var result = wb.DeployLocalXys(group, "tpl.group");
        Assert.Equal(3, result.Instances.Count);
        Guid id = result.Instances[0].Guid;
        wb.CloseProject();
        wb.CreateProject(second.Root, "Second", r => r.AppendStarterResources(null));
        Assert.Empty(wb.Project.Resources!.EntityPackageFiles());
        Assert.Null(wb.World.Find(id));
        wb.CloseProject(); wb.OpenProject(first.Root);
        resources = wb.Project.Resources!;
        Assert.Contains(path, resources.EntityPackageFiles()); Assert.Contains(other, resources.EntityPackageFiles());
        Assert.NotNull(wb.World.Find(id));
        var next = wb.DeployLocalXys(resources.ReadEntityPackage(other), "tpl.group");
        Assert.Equal(3, next.Instances.Count);
        Assert.NotEqual(id, next.Instances[0].Guid);
        Assert.Equal("另一个组", wb.World.Find(next.Instances[0].Guid)!.Name);
        wb.CloseProject();
        Assert.Equal(hashes, new[] { Hash(path), Hash(path + ".asset-id"), Hash(other), Hash(other + ".asset-id") });
    }

    [Fact]
    public void OrdinaryJsonIsNotAnEntityPackageAndEmptyPackageHasNoTemplates()
    {
        using var temp = new TestAssetProject();
        var wb = new Workbench(); wb.CreateProject(temp.Root, "Project", r => r.AppendStarterResources(null));
        var resources = wb.Project.Resources!;
        string empty = resources.CreateEntityPackage("Empty", new XysEditDocument());
        string ordinary = resources.CreateFile(Path.GetDirectoryName(empty)!, "Ordinary.json");
        Assert.Throws<InvalidDataException>(() => resources.ReadEntityPackage(ordinary));
        Assert.Empty(resources.ReadEntityPackage(empty).Templates);
        Assert.Equal("{}", File.ReadAllText(ordinary));
        wb.CloseProject();
    }

    private static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
}