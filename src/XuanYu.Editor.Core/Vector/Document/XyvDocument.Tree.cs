using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed record XyvTreeItem(int Index, Guid Id, int Parent, int Depth, string Kind, string Label, bool Visible);

public sealed partial class XyvDocument
{
    private const string IdentityAttribute = "data-xyv-id";
    private const string PivotAttribute = "data-xyv-pivot";
    public static IEnumerable<XElement> EditableNodes(XElement root)
    {
        foreach (var child in root.Elements().Where(IsLayerElement))
        {
            yield return child;
            if (child.Name == Ns + "g")
                foreach (var nested in EditableNodes(child)) yield return nested;
        }
    }

    private static void EnsureLayerIds(XElement root)
    {
        HashSet<Guid> ids = [];
        foreach (var node in EditableNodes(root))
        {
            if (Guid.TryParse((string?)node.Attribute(IdentityAttribute), out var id) && id != Guid.Empty && ids.Add(id)) continue;
            id = Guid.NewGuid(); ids.Add(id);
            node.SetAttributeValue(IdentityAttribute, id.ToString("N"));
        }
    }

    private State? _treeState;
    private IReadOnlyList<XyvTreeItem> _cachedTree = [];
    public IReadOnlyList<XyvTreeItem> Tree
    {
        get
        {
            if (ReferenceEquals(_treeState, _state)) return _cachedTree;
            var nodes = Nodes(_state.Root).ToArray();
            var indices = nodes.Select((node, index) => (node, index)).ToDictionary(x => x.node, x => x.index);
            _cachedTree = Array.AsReadOnly(nodes.Select((node, index) => new XyvTreeItem(index,
                Guid.TryParse((string?)node.Attribute(IdentityAttribute), out var id) ? id : Guid.Empty,
                indices.GetValueOrDefault(node.Parent!, -1), node.Ancestors().Count() - 1,
                node.Name.LocalName, (string?)node.Element(Ns + "title") ?? (string?)node.Attribute("id") ?? node.Name.LocalName,
                (string?)node.Attribute("display") != "none")).ToArray());
            _treeState = _state; return _cachedTree;
        }
    }
    public int IndexOf(Guid id) => id==Guid.Empty ? -1 : Tree.FirstOrDefault(x => x.Id == id)?.Index ?? -1;
    public void SaveEditable(Stream target)
    {
        if (Layers.Count==0) throw new InvalidOperationException("空文档不能保存为资产。");
        _state.Root.Save(target);
    }
    public void SetVisible(int index, bool visible) => Edit(root => Node(root,index).SetAttributeValue("display", visible ? null : "none"), allowLockChange:true);
    public int SiblingTarget(int index, int delta)
    {
        var node = Node(_state.Root,index);
        var siblings = node.Parent!.Elements().Where(IsLayerElement).ToArray();
        int next = (int)Math.Clamp(Array.IndexOf(siblings,node) + (long)delta, 0L, siblings.Length-1L);
        return Array.IndexOf(Nodes(_state.Root).ToArray(),siblings[next]);
    }
}