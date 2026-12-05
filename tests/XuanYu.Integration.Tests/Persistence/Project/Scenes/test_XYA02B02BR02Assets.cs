using XuanYu.Editor.Pages;
using XuanYu.Editor.Xyv;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02B02BR02Assets : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"XYA-R02-Assets-{Guid.NewGuid():N}");

    [Fact]
    public void ManagedSvgUsesProjectIdentityAndSurvivesRenameAndReopen()
    {
        var wb = new Workbench();
        var a = wb.CreateProject(Path.Combine(_root, "A"), "甲", r => r.AppendStarterResources(null));
        var resources = wb.Project.Resources!;
        var library = resources.Graphics;
        var document = new XyvDocument();
        document.ApplySource("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 10 10'><rect width='10' height='10'/></svg>");
        string path = library.SaveTyped(VectorAssetLibrary.Elements, "Icon", document);
        Guid asset = library.GetOrCreateId(path);
        var item = wb.Scene.CreateSymbolEntity("Unit", path);
        wb.Scene.SetSymbolStyle(item.Id, new BillboardStyle(32, true));
        Assert.Throws<InvalidOperationException>(() => resources.Delete(path));
        wb.SaveProjectScene();
        string moved = resources.Rename(path, "Renamed.svg");
        wb.CloseProject();
        wb.CreateProject(Path.Combine(_root, "B"), "乙", r => r.AppendStarterResources(null));
        Assert.Null(wb.World.Find(item.Id)); Assert.Null(wb.Scene.ManagedAssetLibrary.Find(asset));
        wb.CloseProject(); wb.OpenProject(a.RootPath);
        Assert.Equal(moved, wb.Scene.ManagedAssetLibrary.Find(asset));
        Assert.Equal(moved, wb.Scene.GetSymbolAsset(item.Id)!.SourcePath);
        Assert.Equal(new BillboardStyle(32, true), wb.Scene.GetSymbolStyle(item.Id));
        Assert.Equal(EntityRepresentationKind.Symbol, wb.Scene.GetRepresentation(item.Id));
    }

    [Fact]
    public void ExternalPlainSvgIsCopiedIntoCurrentProjectBeforeBinding()
    {
        var wb = new Workbench(); wb.CreateProject(Path.Combine(_root, "A"), "甲", r => r.AppendStarterResources(null));
        string source = Path.Combine(_root, "Icon.svg");
        File.WriteAllText(source, "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 10 10'><rect width='10' height='10'/></svg>");
        var a = wb.Scene.CreateSymbolEntity("A", source);
        var b = wb.Scene.CreateSymbolEntity("B", source);
        string managed = wb.Scene.GetSymbolAsset(a.Id)!.SourcePath;
        Assert.True(wb.Scene.ManagedAssetLibrary.Contains(managed));
        Assert.Equal(managed, wb.Scene.GetSymbolAsset(b.Id)!.SourcePath);
        Assert.True(File.Exists(source)); Assert.True(wb.ProjectSceneDirty);
        wb.SaveProjectScene(); Assert.False(wb.ProjectSceneDirty);
        wb.Scene.Select(a.Id); Assert.False(wb.ProjectSceneDirty);
        wb.Scene.Rename(a.Id, "改名"); Assert.True(wb.ProjectSceneDirty);
    }

    public void Dispose() { if (Directory.Exists(_root)) Directory.Delete(_root, true); }
}