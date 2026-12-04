using System.Xml.Linq;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Preview;
using XuanYu.Editor.Xyv;
using XuanYu.Render;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYAC03Animation
{
    private static XElement Source(int duration = 2) => XElement.Parse(
        $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect x='10' y='10' width='20' height='20' fill='red'><animate attributeName='x' from='10' to='50' dur='{duration}s' fill='freeze'/></rect></svg>");
    private static XyvDocument Document(int duration)
    {
        var doc = new XyvDocument(); doc.ApplySource(Source(duration).ToString()); return doc;
    }
    private static float Left(RenderMesh mesh) => mesh.Vertices.ToArray().Where((_,i) => i%7 == 0).Min();

    [Fact]
    public void SharedSampleDoesNotRecompileAndTranslationIsNotNormalizedAway()
    {
        var clip = new XyaRuntimeClip("animation/test",Source());
        Assert.Empty(clip.Diagnostics); Assert.Equal(1,clip.TrackCount);
        var first = clip.Sample(0,false)!; var second = clip.Sample(1,false)!;
        Assert.Equal(1,Left(second)-Left(first),4);
        Assert.Same(second,clip.Sample(1.01,false)); Assert.Equal(2L,clip.FrameBuildCount);
        Assert.Same(first,clip.Sample(2,true));
    }

    [Fact]
    public void WorldSamplesIndependentEntityOffsetsAndRefreshesDependency()
    {
        using var isolated = new TestAssetProject();
        var wb = new Workbench(managedAssetProjectRoot: isolated.Root); var scene = wb.Scene; scene.Camera = null;
        var library = scene.ManagedAssetLibrary;
        string name = "c03b-test-"+Guid.NewGuid().ToString("N");
        string elements = library.CreateFolder(VectorAssetLibrary.Elements,name);
        string composites = library.CreateFolder(VectorAssetLibrary.Composites,name);
        try
        {
            string part = library.SaveTyped(elements,"Animated",Document(2));
            var composite = XyvDocument.CreateSymbol(SymbolDocumentKind.Composite);
            composite.AddReference(library,library.GetOrCreateId(part));
            string path = library.SaveTyped(composites,"Assembly",composite);
            var first = scene.CreateLogicEntity(); var second = scene.CreateLogicEntity();
            var a = scene.BindSymbol(first.Id,path); var b = scene.BindSymbol(second.Id,path);
            Assert.Equal(a.Id,b.Id);
            scene.SetSymbolAnimation(first.Id,new(1,0,false,false));
            scene.SetSymbolAnimation(second.Id,new(1,1,false,false));
            var poses = wb.ViewportDraws(800,600).Where(d => d.Visible && d.Mesh.AssetId == a.Id).Select(d => d.Mesh).ToArray();
            Assert.Equal(2,poses.Length); Assert.Equal(1,Math.Abs(Left(poses[0])-Left(poses[1])),4);
            library.Update(part,Document(4)); Assert.Empty(scene.RefreshManagedSymbols());
            Assert.NotEqual(a.Id,scene.GetSymbolAsset(first.Id)!.Id);
            Assert.Equal(scene.GetSymbolAsset(first.Id)!.Id,scene.GetSymbolAsset(second.Id)!.Id);
            Assert.Equal(1d,scene.GetSymbolAnimation(second.Id)!.Value.Offset);
        }
        finally
        {
            Directory.Delete(Path.Combine(library.DirectoryPath,composites),true);
            Directory.Delete(Path.Combine(library.DirectoryPath,elements),true);
        }
    }
}