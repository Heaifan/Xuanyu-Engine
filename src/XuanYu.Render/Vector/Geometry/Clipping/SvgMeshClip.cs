using System.Numerics;

namespace XuanYu.Render;

internal static class SvgMeshClip
{
    public static IReadOnlyList<Vector2[]> Mask(SvgResources resources,SvgViewBox box,string reference,Matrix3x2 world)
    {
        if(!reference.StartsWith("url(#")||!reference.EndsWith(')')) throw new InvalidDataException("无效裁剪引用。");
        var node=resources.Resolve(reference[4..^1]);
        if(node.Name.LocalName!="clipPath"||((string?)node.Attribute("clipPathUnits")??"userSpaceOnUse")!="userSpaceOnUse")
            throw new InvalidDataException("网格裁剪仅支持 userSpaceOnUse。");
        var matrix=SvgTransform.Read((string?)node.Attribute("transform"))*world;
        var contours=node.Elements().SelectMany(child=>
        {
            var m=SvgTransform.Read((string?)child.Attribute("transform"))*matrix;
            return SvgShapes.Read(child).Select(c=>c with { Points=c.Points.Select(p=>Vector2.Transform(p,m)).ToArray() });
        }).ToArray();
        if(contours.Length==0) return [];
        var mask=new SvgMeshBuilder(new(box.CenterX,box.CenterY),box.Extent);
        mask.Fill(contours,Vector3.One,(string?)node.Attribute("clip-rule")=="evenodd");
        if(mask.VertexCount==0) return [];
        var vertices=mask.Build("clip").Vertices.ToArray();
        return Enumerable.Range(0,vertices.Length/21).Select(i=>Enumerable.Range(0,3)
            .Select(j=>new Vector2(vertices[i*21+j*7],vertices[i*21+j*7+1])).ToArray()).ToArray();
    }
}