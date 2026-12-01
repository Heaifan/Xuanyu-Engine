namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public void MoveLineEndpoint(int index, int endpoint, XyvPoint position) => Edit(root =>
    {
        var node = Node(root,index);
        var p = ToLocal(node,position);
        node.SetAttributeValue(endpoint == 0 ? "x1" : "x2", p.X);
        node.SetAttributeValue(endpoint == 0 ? "y1" : "y2", p.Y);
    });
}