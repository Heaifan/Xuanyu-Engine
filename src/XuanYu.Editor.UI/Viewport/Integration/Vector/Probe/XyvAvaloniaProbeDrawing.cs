using Avalonia;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal static class XyvAvaloniaProbeDrawing
{
    public const int Width=240, Height=120;
    public static readonly string[] Names=["线性渐变","径向渐变","整体透明度","独立透明度","路径裁剪","平铺纹理","模糊效果","曲线及描边","文字及复用变换","可见性继承","模糊与原图合成"];
    private static readonly string[] Samples=[
        """<g><linearGradient id="p" x2="0%" y2="100%"><stop offset="0" stop-color="white"/><stop offset="1" stop-color="black"/></linearGradient><rect x="10" y="10" width="220" height="100" fill="url(#p)"/></g>""",
        """<defs><radialGradient id="p"><stop offset="0" stop-color="white"/><stop offset="1" stop-color="black"/></radialGradient></defs><ellipse cx="120" cy="60" rx="100" ry="50" fill="url(#p)"/>""",
        """<g opacity=".5"><rect x="30" y="10" width="110" height="80" fill="red"/><rect x="100" y="30" width="110" height="80" fill="blue"/></g>""",
        """<rect x="30" y="10" width="110" height="80" fill="red" opacity=".5"/><rect x="100" y="30" width="110" height="80" fill="blue" opacity=".5"/>""",
        """<defs><clipPath id="c"><path d="M 20 90 C 20 10 220 10 220 90 Z"/></clipPath></defs><rect x="10" y="10" width="220" height="100" clip-path="url(#c)"/>""",
        """<defs><pattern id="p" x="10" y="10" width="16" height="16" patternUnits="userSpaceOnUse"><rect width="16" height="16" fill="white"/><rect width="8" height="8"/><rect x="8" y="8" width="8" height="8"/></pattern></defs><rect x="10" y="10" width="220" height="100" fill="url(#p)"/>""",
        """<defs><filter id="f" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="5"/></filter></defs><rect x="80" y="35" width="80" height="50" filter="url(#f)"/>""",
        """<path d="M 442 103 C 452 98 466 98 471 102 L 470 160 C 462 164 450 162 442 155 Z" fill="#4682b4" stroke="#000080" stroke-width="3" transform="translate(-420 -80)"/><path d="M75 90 L100 25 L145 90 L210 25" fill="none" stroke="#000080" stroke-width="4" stroke-linecap="round" stroke-linejoin="round" stroke-dasharray="8 4"/>""",
        """<defs><path id="p" d="M0 0 L48 0 L24 40 Z" fill="#4682b4" stroke="#000080" stroke-width="2"/></defs><text x="30" y="38" font-family="Arial" font-size="28">316 · XYV</text><use href="#p" x="40" y="60"/><use href="#p" x="140" y="60"/>""",
        XyvStaticCompatibilityProbe.VisibilitySample,XyvStaticCompatibilityProbe.GlowSample
    ];
    public static void Draw(DrawingContext c,int sample) => ((XyvNativeScene)Document(sample).Visual!).Draw(c,Matrix.Identity);
    private static XyvDocument Document(int sample)
    {
        var doc=new XyvDocument(XyvNativeScene.Compile);
        doc.ApplySource($"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 240 120'>{Samples[sample]}</svg>");
        return doc;
    }
    public static void VerifyDocument()
    {
        VerifyInlineResources();
        XyvCdProbe.Verify();
        XyvStaticCompatibilityProbe.Verify();
        var doc=Document(8); string original=doc.Svg;
        if (doc.Layers.Count!=3 || doc.PickLayer(new(64,75))!=1 || doc.PickLayer(new(164,75))!=2)
            throw new InvalidOperationException("SVG 本地 use 及拾取失败。");
        var before=doc.LayerBounds(2);
        doc.TransformLayer(1,System.Numerics.Matrix3x2.CreateTranslation(20,0));
        if (doc.LayerBounds(2)!=before || doc.PickLayer(new(84,75))!=1 || !doc.Svg.Contains("matrix("))
            throw new InvalidOperationException("SVG 独立变换失败。");
        doc.Undo(); if (doc.Svg!=original) throw new InvalidOperationException("SVG 撤销失败。");
        doc.Redo(); if (!doc.Svg.Contains("matrix(")) throw new InvalidOperationException("SVG 重做失败。");
        var edited=doc.Svg; doc.ApplySource("");
        if (doc.HasDrawable || doc.Layers.Count!=0) throw new InvalidOperationException("SVG 清空失败。");
        doc.Undo(); if (doc.Svg!=edited || !doc.HasDrawable) throw new InvalidOperationException("SVG 清空撤销失败。");
        doc.Delete(1); if (doc.Layers.Count!=2) throw new InvalidOperationException("SVG 删除失败。");
    }
    private static void VerifyInlineResources()
    {
        var doc=new XyvDocument(XyvNativeScene.Compile);
        doc.ApplySource("""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 50">
              <linearGradient id="outer"><stop offset="0" stop-color="white"/><stop offset="1" stop-color="black"/></linearGradient>
              <g id="part"><linearGradient id="inner"><stop offset="0" stop-color="red"/><stop offset="1" stop-color="blue"/></linearGradient>
                <rect x="10" y="10" width="30" height="30" fill="url(#inner)"/>
              </g>
              <rect x="60" y="10" width="30" height="30" fill="url(#outer)"/>
            </svg>
            """);
        if (!doc.Tree.Where(x=>x.Parent<0).Select(x=>x.Kind).SequenceEqual(new[]{"g","rect"}) || doc.PickLayer(new(20,20))!=1 || doc.PickLayer(new(75,20))!=2)
            throw new InvalidOperationException("内联 SVG 资源混入图层或拾取错误。");
        string original=doc.Svg;
        doc.Delete(2);
        if (doc.Layers.Count!=2 || !doc.Svg.Contains("id=\"outer\"") || !doc.Svg.Contains("id=\"inner\""))
            throw new InvalidOperationException("删除图层破坏 SVG 资源。");
        doc.Undo(); if (doc.Svg!=original) throw new InvalidOperationException("内联资源撤销失败。");
    }
}