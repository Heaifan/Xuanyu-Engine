using System.Numerics;
using System.Text;
using XuanYu.Editor.Preview;
using XuanYu.Editor.Xyv;
using XuanYu.Render;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYAC02WorldAssets
{
    [Theory]
    [InlineData("butt",.6f)]
    [InlineData("round",.7f)]
    [InlineData("square",.7f)]
    public void LineCapsChangeActualMeshExtent(string cap,float expected)
    {
        string svg=$"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><g style='stroke-linecap:{cap}' stroke='black' stroke-width='10'><path d='M20 50L80 50' fill='none'/></g></svg>";
        using var stream=new MemoryStream(Encoding.UTF8.GetBytes(svg));
        var vertices=SvgMeshReader.Read("cap",stream).Vertices.ToArray();
        var xs=vertices.Where((_,i)=>i%7==0).ToArray();
        Assert.Equal(expected,xs.Max()-xs.Min(),4);
    }
    [Fact]
    public void RealCompositeCanPreviewAndBindWithSharedMesh()
    {
        using var isolated = new TestAssetProject();
        var scene=new PreviewScene(isolated.Root); var library=scene.ManagedAssetLibrary;
        library.EnsureTypedRoots(); string name="c02-test-"+Guid.NewGuid().ToString("N");
        string elements=library.CreateFolder(VectorAssetLibrary.Elements,name);
        string composites=library.CreateFolder(VectorAssetLibrary.Composites,name);
        try
        {
            var frame=Source("<path d='M50 3L97 50 50 97 3 50Z' fill='#ff8080' stroke='#111' stroke-width='3' stroke-linejoin='round'/>");
            var cross=Source("<g fill='none' stroke='#111' stroke-width='3.4' stroke-linecap='round' stroke-linejoin='round'><path d='M5 5L95 95 M95 5L5 95'/></g>");
            string framePath=library.SaveTyped(elements,"Frame",frame);
            string crossPath=library.SaveTyped(elements,"Cross",cross);
            var doc=XyvDocument.CreateSymbol(SymbolDocumentKind.Composite);
            doc.AddReference(library,library.GetOrCreateId(framePath)); doc.AddReference(library,library.GetOrCreateId(crossPath));
            doc.SetReferenceStrokeSpace(library,[1],true); doc.SetReferenceClip(1,0);
            doc.TransformLayer(1,Matrix3x2.CreateScale(.9f,1.1f));
            string file=library.SaveTyped(composites,"Composite",doc);
            var mesh=scene.ResolveSymbolPreview(file); Assert.True(mesh.TriangleCount>0);
            var first=scene.CreateLogicEntity(); var second=scene.CreateLogicEntity();
            var a=scene.BindSymbol(first.Id,file); var b=scene.BindSymbol(second.Id,file);
            Assert.Equal(a.Id,b.Id); Assert.Same(mesh,scene.SvgAssets.Resolve(a.Id));
            Assert.Equal(file,scene.GetSymbolAsset(second.Id)!.SourcePath);
            Assert.Same(mesh,scene.ResolveSymbolPreview(file));
            cross=Source("<path d='M10 10L90 90 M90 10L10 90' fill='none' stroke='blue' stroke-width='4'/>");
            library.Update(crossPath,cross);
            var updated=scene.ResolveSymbolPreview(file); Assert.NotSame(mesh,updated);
            Assert.Same(updated,scene.ResolveSymbolPreview(file));
        }
        finally
        {
            Directory.Delete(Path.Combine(library.DirectoryPath,composites),true);
            Directory.Delete(Path.Combine(library.DirectoryPath,elements),true);
        }
    }
    private static XyvDocument Source(string body)
    {
        var doc=new XyvDocument(); doc.ApplySource("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100' role='img' aria-label='测试'>"+body+"</svg>"); return doc;
    }
}