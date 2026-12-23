using Avalonia;
using Avalonia.Media.Imaging;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal static class XyvStaticCompatibilityProbe
{
    public const string VisibilitySample = """
        <g visibility="hidden"><rect x="10" y="10" width="20" height="20" fill="red"/>
          <rect x="40" y="10" width="20" height="20" style="visibility:visible" fill="blue"/>
          <g visibility="visible"><rect x="70" y="10" width="20" height="20" visibility="inherit" fill="green"/></g>
          <rect x="100" y="10" width="20" height="20" visibility="collapse"/>
        </g><g display="none"><rect x="130" y="10" width="20" height="20" visibility="visible"/></g>
        """;
    public const string GlowSample = """
        <defs><filter id="f" x="-50%" y="-50%" width="200%" height="200%">
          <feGaussianBlur in="SourceGraphic" stdDeviation="2" result="blur">
            <animate attributeName="stdDeviation" values="2;5;2" dur="7s"/>
          </feGaussianBlur><feMerge><feMergeNode in="blur"/><feMergeNode in="SourceGraphic"/></feMerge>
        </filter></defs><g visibility="visible" filter="url(#f)">
          <rect x="80" y="35" width="80" height="50" fill="red"/>
          <animate attributeName="visibility" values="hidden;visible;hidden" keyTimes="0;0.142;0.195" calcMode="discrete" dur="7s"/>
        </g>
        """;
    private static XyvDocument Document(string content)
    {
        var doc=new XyvDocument(XyvNativeScene.Compile);
        doc.ApplySource($"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 240 120'>{content}</svg>");
        return doc;
    }
    public static void Verify()
    {
        var doc=Document(VisibilitySample);
        Require(doc.Tree.Count==8,"隐藏图层未丢失");
        Require(doc.PickLayer(new(20,20))<0 && doc.LayerBounds(1) is null,"继承隐藏");
        Require(doc.PickLayer(new(50,20))==2 && doc.PickLayer(new(80,20))==4,"显式覆盖及 inherit");
        Require(doc.PickLayer(new(110,20))<0 && doc.PickLayer(new(140,20))<0,"collapse 及 display none");
        string original=doc.Svg;
        doc.ApplySource(original.Replace("visibility=\"hidden\"","visibility=\"visible\"",StringComparison.Ordinal));
        Require(doc.PickLayer(new(20,20))==1,"源码恢复可见性");
        doc.Undo(); Require(doc.Svg==original && doc.PickLayer(new(20,20))<0,"可见性撤销");
        doc.Redo(); Require(doc.PickLayer(new(20,20))==1,"可见性重做");
        VerifyGlow();
    }
    private static void VerifyGlow()
    {
        var doc=Document(GlowSample);
        Require(doc.Animations.Count==2 && doc.Tree.Count==2,"静态导入不丢动画与图层");
        Require(doc.Svg.Contains("feMergeNode") && doc.Svg.Contains("animate"),"原始 SVG 保留");
        var playback=doc.CreatePlayback();
        Require(playback.Channels.Any(c=>c.Attribute=="stdDeviation") && playback.Diagnostics.Any(d=>d.Contains("visibility")),"动画能力边界");
        var scene=(XyvNativeScene)playback.EvaluateVisual(3.5);
        Require(scene.HasDrawable && scene.PickLayer(new(100,50))==1,"求值后可绘制与拾取");
        using var bitmap=new RenderTargetBitmap(new PixelSize(240,120),new Vector(96,96));
        using (var c=bitmap.CreateDrawingContext()) scene.Draw(c,Matrix.Identity);
        string original=doc.Svg;
        try { doc.ApplySource(original.Replace("in=\"blur\"","in=\"missing\"",StringComparison.Ordinal)); }
        catch (InvalidDataException) { Require(doc.Svg==original,"拒绝无效合成且保留文档"); return; }
        throw new InvalidOperationException("无效滤镜未被拒绝。");
    }
    private static void Require(bool ok,string name)
    { if (!ok) throw new InvalidOperationException("A05-03 验证失败："+name); }
}