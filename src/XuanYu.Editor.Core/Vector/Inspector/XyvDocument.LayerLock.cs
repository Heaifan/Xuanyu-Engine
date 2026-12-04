using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    private const string LayerLockAttribute = "data-xyv-locked";
    private bool _detachedPreview;
    private static bool HasLock(XElement node) => (string?)node.Attribute(LayerLockAttribute) == "true";
    public bool IsLayerDirectlyLocked(int index) => HasLock(Node(_state.Root,index));
    public bool IsLayerLocked(int index) => Node(_state.Root,index).AncestorsAndSelf().Any(HasLock);
    public bool IsLayerEditLocked(int index) => IsLayerLocked(index) || EditableNodes(Node(_state.Root,index)).Any(HasLock);

    public void SetLayerLocked(int index, bool locked)
    {
        if (Node(_state.Root,index).Ancestors().Any(HasLock))
            throw new InvalidOperationException("请先解锁父级图层。");
        if (IsLayerDirectlyLocked(index) == locked) return;
        Edit(root =>
        {
            EnsureLayerIds(root);
            Node(root,index).SetAttributeValue(LayerLockAttribute,locked ? "true" : null);
        }, allowLockChange:true);
    }

    private void RequireLayerEditable(int index)
    {
        if (IsLayerEditLocked(index)) throw new InvalidOperationException("图层或其子层已锁定，请先解锁。");
    }

    private void ValidateLayerLocks(XElement next)
    {
        var locked = EditableNodes(_state.Root).Where(HasLock).ToArray();
        if (locked.Length == 0) return;
        var lookup = EditableNodes(next).Where(n => n.Attribute(IdentityAttribute) is not null)
            .ToDictionary(n => (string)n.Attribute(IdentityAttribute)!);
        foreach (var node in locked)
        {
            var id = (string?)node.Attribute(IdentityAttribute);
            if (id is null || !lookup.TryGetValue(id,out var target) || !XNode.DeepEquals(node,target) ||
                !SameAncestors(node,target))
                throw new InvalidOperationException("不能修改、删除或改变锁定图层的父级，请先解锁。");
        }
    }

    private static bool SameAncestors(XElement before,XElement after)
    {
        var a = before.Ancestors().ToArray(); var b = after.Ancestors().ToArray();
        if (a.Length != b.Length) return false;
        for (int i=0;i<a.Length;i++)
        {
            bool root = i == a.Length-1;
            if (a[i].Name != b[i].Name || !LockParentAttributes(a[i],root).SequenceEqual(LockParentAttributes(b[i],root)))
                return false;
        }
        return true;
    }

    private static IEnumerable<string> LockParentAttributes(XElement node,bool root) => node.Attributes()
        .Where(a => !a.IsNamespaceDeclaration && (!root || a.Name.LocalName is not ("viewBox" or "width" or "height")))
        .Select(a=>a.ToString()).Order(StringComparer.Ordinal);
}