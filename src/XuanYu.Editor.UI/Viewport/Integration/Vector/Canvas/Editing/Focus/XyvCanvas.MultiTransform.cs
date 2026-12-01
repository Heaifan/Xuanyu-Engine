using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas
{
    private int[] _gestureIndices = [];

    private static XyvSelectionFrame? CurrentGestureFrame(XyvDocument document, IReadOnlyList<int> indices, int primary) =>
        indices.Count>1 ? XyvObjectGesture.GroupFrame(document,indices) : document.SelectionFrame(primary);

    private void BeginMultiSnap(XyvDocument source)
    {
        var tree = source.Tree;
        bool Visible(int i)
        {
            for (; i >= 0; i = tree[i].Parent) if (!tree[i].Visible) return false;
            return true;
        }
        var layers = tree.Where(t => t.Kind != "g" && Visible(t.Index) && source.LayerBounds(t.Index) is not null).ToArray();
        var selected = layers.Where(t => _gestureIndices.Any(i => IsWithin(source,t.Index,i))).Select(t => t.Index).ToHashSet();
        _movingVertices = selected.SelectMany(source.AlignmentPoints).Distinct().ToArray();
        _snapTargets = layers.Where(t => !selected.Contains(t.Index)).SelectMany(t => source.AlignmentPoints(t.Index)).Distinct().ToArray();
    }
}