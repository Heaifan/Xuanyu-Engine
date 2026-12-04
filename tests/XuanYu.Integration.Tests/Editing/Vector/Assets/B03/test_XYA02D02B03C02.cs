using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02D02B03C02
{
    [Fact]
    public void SharedTreeSelectionBrowsesActualProjectFoldersAndFiles()
    {
        using var temp=new TestAssetProject(); var context=new ProjectContext();
        context.Create(temp.Root,"Project"); var resources=context.Resources!; var lib=resources.Graphics;
        string root=resources.Project.RootPath; lib.EnsureTypedRoots();
        string folder=lib.CreateFolder(VectorAssetLibrary.Elements,"C02");
        var doc=new XyvDocument(); doc.AddRectangle(10,10,20,20);
        string part=lib.SaveTyped(folder,"C02-Part",doc);
        string sibling=lib.SaveTyped(VectorAssetLibrary.Elements,"C02-Other",doc);
        Assert.Equal("",lib.ProjectBrowseFolder(root,root,true));
        Assert.Equal("",lib.ProjectBrowseFolder(root,lib.DirectoryPath,true));
        Assert.Equal(folder,lib.ProjectBrowseFolder(root,part,false));
        Assert.Equal(folder,lib.ProjectBrowseFolder(root,Path.GetDirectoryName(part)!,true));
        Assert.Null(lib.ProjectBrowseFolder(root,Path.Combine(root,"Entities"),true));
        Assert.Equal(new[]{part},lib.BrowseProjectFolder(folder,"C02"));
        Assert.Contains(sibling,lib.BrowseProjectFolder("","C02"));
        Assert.Contains(part,lib.BrowseProjectFolder("","C02"));
    }

    [Fact]
    public void DetailIdentityAndReferencesSurviveMoveAndProtectDeletion()
    {
        using var temp=new TestAssetProject(); var context=new ProjectContext();
        context.Create(temp.Root,"Project"); var resources=context.Resources!; var lib=resources.Graphics;
        var doc=new XyvDocument(); doc.AddRectangle(10,10,20,20);
        string part=lib.SaveTyped(VectorAssetLibrary.Elements,"C02-Part",doc); Guid id=lib.GetOrCreateId(part);
        var composite=XyvDocument.CreateSymbol(SymbolDocumentKind.Composite); composite.AddReference(lib,id);
        string symbol=lib.SaveTyped(VectorAssetLibrary.Composites,"C02-Symbol",composite);
        string folder=lib.CreateFolder(VectorAssetLibrary.Elements,"C02-Moved");
        string moved=lib.Move(part,folder,"C02-Renamed");
        Assert.Equal(id,resources.ReadIdentity(moved)); Assert.Equal(moved,lib.Find(id));
        Assert.Contains(resources.InspectReferences().References,r=>r.SourcePath==symbol && r.TargetId==id && r.TargetPath==moved);
        Assert.DoesNotContain(part,lib.BrowseProjectFolder("","C02"));
        Assert.Contains(moved,lib.BrowseProjectFolder(folder,"C02"));
        Assert.Throws<InvalidOperationException>(()=>lib.Delete(moved));
    }
}