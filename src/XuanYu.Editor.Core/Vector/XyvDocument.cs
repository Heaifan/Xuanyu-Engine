using System.Xml;
using System.Xml.Linq;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    private static readonly XNamespace Ns = "http://www.w3.org/2000/svg";
    private readonly Stack<State> _undo = new(), _redo = new();
    private State _state = new(new XElement(Ns + "svg", new XAttribute("xmlns", Ns.NamespaceName), new XAttribute("viewBox", "0 0 100 100")), null, new(0, 0, 100, 100), []);
    private sealed record State(XElement Root, RenderMesh? Mesh, SvgViewBox ViewBox, IReadOnlyList<SvgLayerRange> Ranges,
        IXyvVisual? Visual = null, IReadOnlyList<XyvAnimationInfo>? Animations = null);

    public RenderMesh? Mesh => _state.Mesh;
    public SvgViewBox ViewBox => _state.ViewBox;
    public string Svg => _state.Root.ToString();
    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    public IReadOnlyList<string> Layers => Nodes(_state.Root).Select(e => e.Name.LocalName).ToArray();
    public IReadOnlyList<XyvAnimationInfo> Animations => _state.Animations ?? Array.Empty<XyvAnimationInfo>();

    public void Open(Stream source)
    {
        using var reader = XmlReader.Create(source, ReaderSettings());
        var next = Compile(ReadRoot(reader));
        _state = next;
        _undo.Clear(); _redo.Clear();
    }
    public bool ApplySource(string svg)
    {
        if (string.IsNullOrWhiteSpace(svg)) return Clear();
        using var source = new StringReader(svg);
        using var reader = XmlReader.Create(source, ReaderSettings());
        return Commit(ReadRoot(reader));
    }
    public void Export(Stream target)
    {
        if (!HasDrawable) throw new InvalidOperationException("空画布不能发布为引擎资产。");
        _state.Root.Save(target);
    }
    public void Undo()
    {
        if (_undo.Count == 0) return;
        _redo.Push(_state); _state = _undo.Pop();
    }
    public void Redo()
    {
        if (_redo.Count == 0) return;
        _undo.Push(_state); _state = _redo.Pop();
    }
    private void Edit(Action<XElement> change, bool allowLockChange = false)
    {
        var root = new XElement(_state.Root);
        change(root);
        Commit(root, allowLockChange);
    }
    private bool Commit(XElement root, bool allowLockChange = false)
    {
        RemoveDeletedClipTargets(root,_state.Root);
        if (XNode.DeepEquals(root, _state.Root)) return false;
        var next = Compile(root, allowEmpty: true);
        if (XNode.DeepEquals(next.Root, _state.Root)) return false;
        return CommitState(next, allowLockChange);
    }
    private bool CommitState(State next, bool allowLockChange = false)
    {
        if (!allowLockChange && !_detachedPreview) ValidateLayerLocks(next.Root);
        _undo.Push(_state); _redo.Clear(); _state = next;
        return true;
    }
    private State Compile(XElement root, bool allowEmpty = false)
    {
        if (_compileVisual is not null || EditableNodes(root).Any(HasLock)) EnsureLayerIds(root);
        var animations = XyvSvgAnimationReader.Read(root);
        var frame = animations.Count == 0 ? root : XyvSvgAnimationReader.BaseFrame(root);
        if (_compileVisual is { } compile)
        {
            var visual = compile(frame);
            if (!visual.HasDrawable && !allowEmpty && !EditableNodes(root).Any()) throw new InvalidDataException("SVG 没有可绘制的图元。");
            return new(root, null, visual.ViewBox, [], visual, animations);
        }
        List<SvgLayerRange> ranges = [];
        var mesh = SvgMeshReader.ReadDocument("xyv/preview", MaterializeInstanceClips(frame), out var viewBox, ranges);
        if (mesh is null && !allowEmpty) throw new InvalidDataException("SVG 没有可绘制的图元。");
        return new(root, mesh, viewBox, ranges, Animations: animations);
    }
}