using System.Xml.Linq;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed record XyvLayerInfo(string Kind, string? Label);

public sealed partial class XyvDocument
{
    public IReadOnlyList<XyvLayerInfo> LayerInfos => Nodes(_state.Root)
        .Select(e => new XyvLayerInfo(e.Name.LocalName,
            (string?)e.Element(Ns + "title") ?? (string?)e.Attribute("id"))).ToArray();

    public RenderMesh? LayerThumbnail(int index)
    {
        if (Visual is not null) return null;
        var range = _state.Ranges[index];
        if (range.VertexCount == 0) return null;
        var vertices = Mesh!.Vertices.Span.Slice(range.FirstVertex * 7, range.VertexCount * 7).ToArray();
        var bounds = LayerBounds(index)!.Value;
        float extent = (float)Math.Max(bounds.Right - bounds.Left, bounds.Bottom - bounds.Top);
        if (extent <= 0) return null;
        for (int i = 0; i < vertices.Length; i += 7)
        {
            var point = DocumentPoint(vertices, i);
            vertices[i] = (float)((point.X - bounds.Center.X) / extent);
            vertices[i+1] = (float)((point.Y - bounds.Center.Y) / extent);
        }
        return new RenderMesh("xyv/layer-thumbnail", vertices);
    }

    public void RenameLayer(int index, string name)
    {
        name = name.Trim();
        if (name.Length == 0) throw new ArgumentException("图层名称不能为空。", nameof(name));
        Edit(root =>
        {
            var node = Node(root, index);
            var title = node.Element(Ns + "title");
            if (title is null) node.AddFirst(new XElement(Ns + "title", name));
            else title.Value = name;
        });
    }

    public void MoveLayer(int index, int target) => Edit(root =>
    {
        if (index == target) return;
        RequireLayerEditable(index);
        var node = Node(root, index);
        var anchor = Node(root, target);
        if (node.Parent != anchor.Parent) throw new InvalidOperationException("只能在同级图层内排序。");
        node.Remove();
        if (index < target) anchor.AddAfterSelf(node);
        else anchor.AddBeforeSelf(node);
    });
}