using XuanYu.Editor.Preview;
using XuanYu.Editor.Preview.Persistence;
using XuanYu.Editor.Xyv;
using XuanYu.Render;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_E605BAssetManagement : IDisposable
{
    private readonly DirectoryInfo _temp=Directory.CreateTempSubdirectory("xye-e605b-");
    private static XyvDocument Shape()
    { var d=new XyvDocument(); d.AddRectangle(40,40,20,10); return d; }
    [Fact]
    public void RecursiveLibraryMoveAndRenamePreserveIdentityAndContents()
    {
        var library=new VectorAssetLibrary(_temp.FullName);
        string folder=library.CreateFolder("","army"); string child=library.CreateFolder(folder,"units");
        string path=library.Save(child,"Tank",Shape()); Guid id=library.GetOrCreateId(path);
        Assert.Equal(path,Assert.Single(library.Search("army")));
        string moved=library.Move(path,"","Renamed"); Assert.False(File.Exists(path));
        Assert.Equal(moved,new VectorAssetLibrary(_temp.FullName).Find(id));
        string nested=library.Move(moved,child,"Renamed");
        string next=library.MoveFolder(folder,"","land"); Assert.Equal("land",next);
        Assert.False(File.Exists(nested)); Assert.Equal(id,library.GetOrCreateId(library.Find(id)!));
        library.Delete(library.Find(id)!); Assert.Null(library.Find(id));
    }
    [Fact]
    public void ManagedRenderFitAndRevisionCacheUseRealSvg()
    {
        var library=new VectorAssetLibrary(_temp.FullName);
        string path=library.Save("Small",Shape()); Guid id=library.GetOrCreateId(path);
        var catalog=new SvgAssetCatalog(); var entry=catalog.RegisterManaged(path,id); var mesh=catalog.Resolve(entry.Id);
        float[] xs=mesh.Vertices.ToArray().Where((_,i)=>i%7==0).ToArray();
        Assert.Equal(1,xs.Max()-xs.Min(),4); Assert.Equal(0,(xs.Max()+xs.Min())/2,4);
        Assert.Same(mesh,catalog.Resolve(catalog.RegisterManaged(path,id).Id));
        var updated=Shape(); updated.AddCircle(80,80,5); library.Update(path,updated);
        Assert.NotEqual(entry.Id,catalog.RegisterManaged(path,id).Id); Assert.Equal(id,library.GetOrCreateId(path));
    }
    [Fact]
    public void SavedSceneResolvesManagedGuidAfterAssetRename()
    {
        var library=VectorAssetLibrary.ForProject(_temp.FullName);
        string folder=library.CreateFolder("","test-"+Guid.NewGuid().ToString("N"));
        try
        {
            string original=library.Save(folder,"Before",Shape()); var id=library.GetOrCreateId(original);
            var scene=new PreviewScene(_temp.FullName); var entity=scene.CreateLogicEntity(); scene.BindSymbol(entity.Id,original);
            string file=Path.Combine(_temp.FullName,"scene.xyscene"); SceneFile.Save(scene,file);
            string moved=library.Move(original,folder,"After");
            Assert.True(scene.UsesManagedAsset(id)); Assert.Equal(moved,scene.GetSymbolAsset(entity.Id)!.SourcePath);
            var restored=new PreviewScene(_temp.FullName); SceneFile.Load(restored,file);
            Assert.Equal(moved,restored.GetSymbolAsset(entity.Id)!.SourcePath);
            Assert.True(restored.UsesManagedAsset(id));
        }
        finally { Directory.Delete(Path.Combine(library.DirectoryPath,folder),true); }
    }
    public void Dispose()=>_temp.Delete(true);
}