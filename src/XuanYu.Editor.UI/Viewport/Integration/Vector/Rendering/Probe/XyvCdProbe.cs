using System.Numerics;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal static class XyvCdProbe
{
    public static void Verify()
    {
        XyvLayerManagementProbe.Verify();
        var doc=new XyvDocument(XyvNativeScene.Compile);
        doc.ApplySource("""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100">
              <g transform="translate(10 20)"><rect width="10" height="10"/><rect x="20" width="10" height="10"/></g>
            </svg>
            """);
        var ids=doc.Tree.Select(x=>x.Id).ToArray();
        Require(ids.Length==3 && ids.Distinct().Count()==3 && doc.PickLayer(new(15,25))==1,"递归拾取与身份");
        var original=doc.Svg; var b=doc.LayerBounds(1);
        int group=doc.GroupLayers([1,2]); Require(doc.Tree.Count==4 && doc.LayerBounds(doc.IndexOf(ids[1]))==b,"无损组合");
        doc.SetPivot(group,new(10,20)); doc.TransformLayer(group,Matrix3x2.CreateTranslation(5,0));
        Require(doc.PickLayer(new(20,25))==doc.IndexOf(ids[1]),"父子变换");
        doc.Ungroup(group); Require(doc.Tree.Count==3 && doc.PickLayer(new(20,25))==1,"无损拆组");
        using var stream=new MemoryStream(); doc.Export(stream); stream.Position=0;
        var reopened=new XyvDocument(XyvNativeScene.Compile); reopened.Open(stream);
        Require(reopened.Tree.Select(x=>x.Id).SequenceEqual(ids),"稳定身份保存");
        doc.Undo(); doc.Undo(); doc.Undo(); doc.Undo(); Require(doc.Svg==original,"组合历史");
        doc.SetVisible(1,false); Require(doc.PickLayer(new(15,25))==-1,"递归隐藏与拾取");
        doc.Undo(); Require(doc.PickLayer(new(15,25))==1,"显示历史");
        doc.AlignLayers([1,2],true,false); Require(doc.LayerBounds(1)!.Value.Left==doc.LayerBounds(2)!.Value.Left,"同级对齐");
        doc.Undo(); Require(doc.Svg==original,"对齐历史");
        doc.DeleteLayersById([ids[1]]);
        Require(doc.Tree.Count==2 && doc.IndexOf(ids[1])<0 && doc.PickLayer(new(15,25))<0,"子层删除");
        doc.Undo(); Require(doc.Svg==original,"删除撤销");
        doc.DeleteLayersById([ids[0],ids[1]]);
        Require(doc.Tree.Count==0 && !doc.HasDrawable,"父子多选删除");
        doc.Undo(); Require(doc.Svg==original,"父子删除撤销");
    }
    private static void Require(bool ok,string name) { if(!ok) throw new InvalidOperationException("CD 验证失败："+name); }
}