using Avalonia;
using Avalonia.Media.Imaging;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal static class XyvLayerManagementProbe
{
    public static void Verify()
    {
        var doc = new XyvDocument(XyvNativeScene.Compile);
        doc.ApplySource("""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100">
              <g id="a" transform="translate(10 20)"><rect id="r" width="10" height="10"/><circle cx="20" cy="5" r="3"/></g>
              <g id="b" transform="translate(40 0)"><rect width="5" height="5" opacity="0"/></g>
            </svg>
            """);
        var ids = doc.Tree.Select(x => x.Id).ToArray(); string original = doc.Svg;
        var bounds = doc.LayerBounds(1);
        Require(doc.MoveLayers([ids[1]], ids[3], XyvLayerDrop.Inside), "跨组拖动");
        int moved = doc.IndexOf(ids[1]);
        Require(doc.Tree[moved].Parent == doc.IndexOf(ids[3]) && doc.LayerBounds(moved) == bounds, "坐标和身份保持");
        doc.Undo(); Require(doc.Svg == original, "拖动一次撤销");
        doc.Redo(); Require(doc.Tree[doc.IndexOf(ids[1])].Parent == doc.IndexOf(ids[3]), "拖动重做");
        doc.Undo();
        try { doc.MoveLayers([ids[0]], ids[1], XyvLayerDrop.After); throw new Exception("循环层级未拒绝"); }
        catch (InvalidOperationException) { Require(doc.Svg == original, "拒绝循环且不提交"); }
        Require(doc.MoveLayers([ids[2]], ids[1], XyvLayerDrop.Before), "同级排序");
        Require(doc.IndexOf(ids[2]) < doc.IndexOf(ids[1]), "排序位置");
        doc.Undo(); Require(doc.Svg == original, "排序撤销");
        Require(doc.MoveLayers([ids[1], ids[2]], ids[3], XyvLayerDrop.Inside), "多选跨组");
        Require(doc.IndexOf(ids[1]) < doc.IndexOf(ids[2]), "多选相对顺序");
        doc.Undo(); Require(doc.Svg == original, "多选撤销");
        Require(doc.SetLayersVisible([ids[1], ids[2]], false), "批量隐藏");
        Require(doc.LayerBounds(1) is null && doc.LayerBounds(2) is null, "隐藏不参与拾取边界");
        doc.Undo(); Require(doc.Svg == original, "批量显隐一次撤销");
        var scene = (XyvNativeScene)doc.Visual!;
        Require(scene.ThumbnailBounds(4) is { Width: > 0, Height: > 0 }, "透明对象几何缩略图");
        Require(scene.PickLayer(new(15, 25), [2]) == -1, "隔离拾取");
        using var bitmap = new RenderTargetBitmap(new PixelSize(100, 100), new Vector(96, 96));
        using (var c = bitmap.CreateDrawingContext())
        { scene.DrawLayerFocus(c, Matrix.Identity, [1, 2], .25); scene.DrawLayerFocus(c, Matrix.Identity, [4], 0); }
        Require(doc.Svg == original, "聚焦隔离不写 SVG");
        VerifyGroupChannels();
    }
    private static void VerifyGroupChannels()
    {
        var doc = new XyvDocument(XyvNativeScene.Compile);
        doc.ApplySource("""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100">
              <g id="gear"><rect width="10" height="10"><animate attributeName="opacity" values="0;1" dur="2s"/></rect>
                <circle cx="20" cy="10" r="5"><animate attributeName="r" values="5;8" dur="2s"/></circle></g>
              <rect x="50" width="10" height="10"><animate attributeName="opacity" values="1;0" dur="2s"/></rect>
            </svg>
            """);
        var tree = doc.Tree; var p = doc.CreatePlayback();
        Require(p.TrackCount == 3, "组联动样例可求值");
        Require(XyvLayerChannelSelection.Sources(doc, p, [tree[0].Id]).SequenceEqual(new[] { 0, 1 }), "编组包含子通道");
        Require(XyvLayerChannelSelection.Layers(doc, [1, 0]).SequenceEqual(new[] { tree[2].Id, tree[1].Id }), "通道还原实际图层身份");
    }
    private static void Require(bool ok, string name)
    { if (!ok) throw new InvalidOperationException("L01-ABC 验证失败：" + name); }
}