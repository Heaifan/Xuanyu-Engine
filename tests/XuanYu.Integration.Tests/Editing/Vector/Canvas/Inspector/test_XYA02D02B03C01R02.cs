using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02D02B03C01R02
{
    [Fact]
    public void AbsoluteTransformUsesDocumentPivotAndPreservesGeometryOnUndo()
    {
        var doc=XyvDocument.CreateBlank(); doc.AddRectangle(10,20,30,40);
        var initial=doc.InspectorTransform(0)!.Value;
        Assert.Equal(25,initial.Position.X,3); Assert.Equal(40,initial.Position.Y,3);
        doc.SetInspectorTransform(0,XyvTransformField.X,100);
        var moved=doc.InspectorTransform(0)!.Value;
        Assert.Equal(100,moved.Position.X,3); Assert.Equal(initial.Position.Y,moved.Position.Y,3);
        doc.SetInspectorTransform(0,XyvTransformField.Rotation,30);
        var rotated=doc.InspectorTransform(0)!.Value;
        Assert.Equal(30,rotated.Degrees,3); Assert.Equal(moved.Position.X,rotated.Position.X,3);
        doc.SetInspectorTransform(0,XyvTransformField.ScaleX,2);
        var scaled=doc.InspectorTransform(0)!.Value;
        Assert.Equal(2,scaled.ScaleX,3); Assert.Equal(1,scaled.ScaleY,3);
        Assert.Equal(rotated.Position.X,scaled.Position.X,3); Assert.Equal(rotated.Position.Y,scaled.Position.Y,3);
        doc.Undo(); Assert.Equal(1,doc.InspectorTransform(0)!.Value.ScaleX,3);
        doc.Redo(); Assert.Equal(2,doc.InspectorTransform(0)!.Value.ScaleX,3);
    }
    [Fact]
    public void LockedLayerRejectsEditsAndSupportsVisibilityUndoAndReload()
    {
        var doc=XyvDocument.CreateBlank(); doc.AddRectangle(10,10,30,20); doc.AddCircle(80,60,10);
        var vertices=doc.Mesh!.Vertices.ToArray();
        doc.SetLayerLocked(0,true); string locked=doc.Svg;
        Assert.Equal(vertices,doc.Mesh!.Vertices.ToArray());
        Assert.True(doc.IsLayerLocked(0));
        Assert.Throws<InvalidOperationException>(()=>doc.Translate(0,5,0));
        Assert.Throws<InvalidOperationException>(()=>doc.Delete(0));
        Assert.Throws<InvalidOperationException>(()=>doc.MoveLayer(0,1));
        Assert.Throws<InvalidOperationException>(()=>doc.BringToFront(0));
        Assert.Throws<InvalidOperationException>(()=>doc.SetPaintValue(0,"fill","red"));
        Assert.Equal(locked,doc.Svg);
        doc.SetVisible(0,false); Assert.False(doc.Tree[0].Visible); Assert.True(doc.IsLayerLocked(0));
        doc.Undo(); Assert.Equal(locked,doc.Svg);
        doc.Translate(1,4,0); Assert.True(doc.IsLayerLocked(0));
        using var stream=new MemoryStream(); doc.SaveEditable(stream); stream.Position=0;
        var loaded=new XyvDocument(); loaded.Open(stream); Assert.True(loaded.IsLayerLocked(0));
        loaded.SetLayerLocked(0,false); Assert.False(loaded.IsLayerLocked(0));
        loaded.Undo(); Assert.True(loaded.IsLayerLocked(0));
        loaded.Redo(); loaded.Translate(0,3,0); Assert.False(loaded.IsLayerLocked(0));
    }
    [Fact]
    public void LockedChildProtectsParentAndExportDoesNotChangeOriginal()
    {
        var doc=XyvDocument.ParsePreview("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><g><rect x='10' y='10' width='20' height='20' data-xyv-locked='true'/></g></svg>");
        Assert.True(doc.IsLayerEditLocked(0)); string before=doc.Svg;
        Assert.Throws<InvalidOperationException>(()=>doc.Translate(0,10,0));
        Assert.Throws<InvalidOperationException>(()=>doc.ApplySource(before.Replace("width=\"20\"","width=\"25\"")));
        var asset=doc.PrepareAsset(VectorExportKind.Original,0,VectorExportRange.Custom,null,new(0,0,80,80),0);
        Assert.Equal(80,asset.ViewBox.Width,3); Assert.Equal(before,doc.Svg);
        Assert.Throws<InvalidOperationException>(()=>asset.Translate(0,10,0));
    }
    [Fact]
    public void DuplicatedLayerDoesNotInheritSourceLock()
    {
        var doc=XyvDocument.CreateBlank(); doc.AddRectangle(10,10,30,20); doc.SetLayerLocked(0,true);
        var copy=doc.PasteLayers(doc.CopyLayers([0]));
        Assert.Single(copy); Assert.False(doc.IsLayerEditLocked(copy[0])); Assert.True(doc.IsLayerLocked(0));
        doc.Translate(copy[0],5,0);
    }
    [Fact]
    public void OpacityReadsLocalValueAndUndoRestoresIt()
    {
        var doc=XyvDocument.CreateBlank(); doc.AddRectangle(10,10,30,20);
        doc.SetPaintValue(0,"stroke","none");
        Assert.Equal(1f,doc.LayerOpacity(0));
        doc.SetPaintValue(0,"opacity","0.35"); Assert.Equal(.35f,doc.LayerOpacity(0),3);
        var mesh=doc.Mesh!; var vertices=mesh.Vertices.ToArray();
        Assert.All(Enumerable.Range(0,mesh.VertexCount),i=>Assert.Equal(.35f,vertices[i*7+6],3));
        doc.Undo(); Assert.Equal(1f,doc.LayerOpacity(0));
    }

    [Fact]
    public void MeshRejectsUnsupportedCompositeOpacityWithoutChangingDocument()
    {
        var doc=XyvDocument.CreateBlank(); doc.AddRectangle(10,10,30,20);
        string before=doc.Svg;
        Assert.Throws<InvalidDataException>(()=>doc.SetPaintValue(0,"opacity","0.35"));
        Assert.Equal(before,doc.Svg); Assert.Equal(1f,doc.LayerOpacity(0));
    }

    [Fact]
    public void LockMetadataDoesNotPermitUnknownSvgAttributes()
    {
        var doc=XyvDocument.CreateBlank(); doc.AddRectangle(10,10,30,20);
        doc.SetLayerLocked(0,true); string before=doc.Svg;
        Assert.Throws<InvalidDataException>(()=>doc.ApplySource(before.Replace("data-xyv-locked=", "data-xyv-unknown=")));
        Assert.Equal(before,doc.Svg);
    }
}