using System.Globalization;

namespace XuanYu.Editor.Xyv;

public enum VectorExportRange { Auto, Canvas, Custom }
public enum VectorExportKind { Original, CurrentFrame }

public sealed partial class XyvDocument
{
    public XyvDocument PrepareAsset(VectorExportKind kind, double seconds, VectorExportRange range,
        XyvBounds? visibleBounds, XyvBounds? customBounds, double paddingPercent)
    {
        var result = CreateExportPreview();
        if (kind == VectorExportKind.CurrentFrame)
        {
            var playback = CreatePlayback();
            if (playback.Diagnostics.Count != 0) throw new InvalidOperationException("存在不可求值的动画，不能导出指定帧。");
            result.ApplySource(playback.EvaluateSvg(seconds));
        }
        if (!result.HasDrawable) throw new InvalidOperationException("空画布不能导出。");
        if (range == VectorExportRange.Canvas) { result._detachedPreview=false; return result; }
        if (range == VectorExportRange.Auto && result.Animations.Count > 0)
            throw new InvalidOperationException("完整动画请保留画布或指定导出范围，不能仅按基准帧裁切。");
        var b = range == VectorExportRange.Custom ? customBounds : visibleBounds ?? result.DrawableBounds();
        if (b is not { } bounds || bounds.Right <= bounds.Left || bounds.Bottom <= bounds.Top)
            throw new InvalidOperationException("导出范围必须有正宽高。");
        double pad = range == VectorExportRange.Auto ? Math.Max(bounds.Right-bounds.Left,bounds.Bottom-bounds.Top)*paddingPercent/100 : 0;
        result.SetCanvasSize((float)(bounds.Left-pad), (float)(bounds.Top-pad),
            (float)(bounds.Right-bounds.Left+2*pad), (float)(bounds.Bottom-bounds.Top+2*pad));
        result._detachedPreview=false; return result;
    }
    public XyvBounds? DrawableBounds()
    {
        var boxes = Enumerable.Range(0, Layers.Count).Select(LayerBounds).OfType<XyvBounds>().ToArray();
        return boxes.Length == 0 ? null : new(boxes.Min(b=>b.Left),boxes.Min(b=>b.Top),boxes.Max(b=>b.Right),boxes.Max(b=>b.Bottom));
    }

    internal XyvDocument CreateReferenceAsset(VectorAssetLibrary library, Guid id)
    {
        var result = CreateSymbol(SymbolDocumentKind.Composite, _compileVisual);
        var box = ViewBox;
        result.SetCanvasSize(box.X, box.Y, box.Width, box.Height);
        result.AddReference(library, id, new XyvPoint(box.CenterX, box.CenterY));
        return result;
    }
}