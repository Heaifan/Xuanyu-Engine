using System.Numerics;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;
using XuanYu.Editor.Xyv;
using XuanYu.Render;

namespace XuanYu.Editor.UI;

internal sealed class XyvNativeScene : IXyvVisual
{
    private readonly XyvNativeNode _root;
    private readonly List<Entry> _layers = [];
    private sealed record Entry(XyvNativeNode Node, Matrix3x2 World, XyvNativeNode[] Path);
    public XyvNativeScene(SvgViewBox box,XyvNativeNode root)
    {
        ViewBox=box; _root=root;
        foreach(var node in root.Children) Add(node,root.Matrix,[]);
    }
    private void Add(XyvNativeNode node,Matrix3x2 parent,XyvNativeNode[] path)
    {
        var world=node.Matrix*parent; XyvNativeNode[] next=[..path,node];
        _layers.Add(new(node,world,next));
        if(node.IsGroup) foreach(var child in node.Children) Add(child,world,next);
    }
    public SvgViewBox ViewBox { get; }
    public bool HasDrawable => _root.Bounds is not null;
    public Rect? Bounds => _root.ParentBounds;
    public static IXyvVisual Compile(XElement root) => new XyvNativeCompiler(root).Compile();
    private bool Visible(Entry e) => _root.Bounds is not null && e.Path.All(n=>n.Bounds is not null);
    public XyvBounds? LayerBounds(int index) => SelectionFrame(index) is { } frame
        ? Convert(XyvNativeNode.Map(new Rect(frame.Bounds.Left,frame.Bounds.Top,
            frame.Bounds.Right-frame.Bounds.Left,frame.Bounds.Bottom-frame.Bounds.Top),frame.LocalToDocument)) : null;
    public XyvSelectionFrame? SelectionFrame(int index)
    {
        var e=_layers[index];
        return Visible(e) && e.Node.Bounds is { } b && Matrix3x2.Invert(e.World,out _)
            ? new(Convert(b),e.World) : null;
    }
    public int PickLayer(XyvPoint p)
    {
        for(int i=_layers.Count-1;i>=0;i--)
        {
            var entry=_layers[i];
            if(!_root.Local(new Point(p.X,p.Y),out var local)) return -1;
            bool valid=true;
            foreach(var node in entry.Path.Take(entry.Path.Length-1))
            { if(!node.Local(local,out local)) { valid=false; break; } }
            if(valid && entry.Node.Hit(local)) return i;
        }
        return -1;
    }
    public void Draw(DrawingContext c,Matrix transform,int index=-1)
    {
        using var view=c.PushTransform(transform);
        if(index<0) _root.Draw(c); else _root.Draw(c,_layers[index].Path);
    }
    public Rect? ThumbnailBounds(int index) => index<0 ? Bounds : LayerBounds(index) is { } b
        ? new Rect(b.Left,b.Top,b.Right-b.Left,b.Bottom-b.Top) : null;
    private static XyvBounds Convert(Rect b) => new(b.Left,b.Top,b.Right,b.Bottom);
}