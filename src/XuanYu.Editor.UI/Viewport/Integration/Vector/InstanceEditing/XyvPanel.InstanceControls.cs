using System.Numerics;
using Avalonia.Controls;
using XuanYu.Editor.Xyv;
using Avalonia.Layout;
using XuanYu.Editor.UI.Right;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly StackPanel _instanceControls=new() { Spacing=4,IsVisible=false };
    private readonly TextBox _instanceOpacity=new() { Text="1" };
    private readonly TextBox _instanceScaleX=new() { Text="1" }, _instanceScaleY=new() { Text="1" };
    private Control BuildInstanceControls()
    {
        _instanceControls.Children.Add(Hint("仅修改当前引用；颜色覆盖已有着色区域。"));
        var form=RightRepresentationEditor.FormBody();
        form.Children.Add(RightRepresentationEditor.Field("不透明度",_instanceOpacity));
        form.Children.Add(RightRepresentationEditor.Field("相对缩放 X",_instanceScaleX));
        form.Children.Add(RightRepresentationEditor.Field("相对缩放 Y",_instanceScaleY));
        _instanceControls.Children.Add(form);
        var row=new WrapPanel { Orientation=Orientation.Horizontal };
        Add(row,"应用缩放",ApplyInstanceScale);
        Add(row,"应用透明度",()=>ApplyPaint("opacity",_instanceOpacity.Text??"1"));
        Add(row,"恢复外观",()=>ResetInstance(false));
        Add(row,"恢复节点",()=>ResetInstance(true));
        Add(row,"编辑原件",OpenReferenceSource);
        _instanceControls.Children.Add(row); _instanceControls.Children.Add(BuildReferenceOptions()); return _instanceControls;
    }
    private void RefreshInstanceControls(int index,bool selected)
    {
        _instanceControls.IsVisible=selected && _document.ReferenceId(index) is not null;
        if(_instanceControls.IsVisible) { _instanceOpacity.Text=_document.ReferencePaintValue(index,"opacity"); RefreshReferenceOptions(index); }
    }
    private void ApplyInstanceScale()
    {
        static float Scale(string? text)=>float.TryParse(text,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float s) && float.IsFinite(s) && s>0
            ? s:throw new InvalidOperationException("缩放比例必须为正数。");
        float x=Scale(_instanceScaleX.Text),y=Scale(_instanceScaleY.Text);
        PrepareSourceEdit(); if(_animationMode) PauseAnimation(); int index=_layers.SelectedIndex;
        if(index<0 || _document.ReferenceId(index) is null || _document.Pivot(index) is not { } center)
            throw new InvalidOperationException("请选择有可见几何的引用图层。");
        _document.TransformLayer(index,Matrix3x2.CreateScale(x,y,new Vector2((float)center.X,(float)center.Y)),lockStroke:true);
        _instanceScaleX.Text=_instanceScaleY.Text="1"; Refresh(index); if(_animationMode) EnterAnimation(false);
    }
    private void ResetInstance(bool nodes)
    {
        PrepareSourceEdit(); if(_animationMode) PauseAnimation(); int index=_layers.SelectedIndex;
        if(index<0) throw new InvalidOperationException("请选择引用图层。");
        if(nodes) _document.ResetReferenceNodes(_sharedLibrary,index,ReferenceOwner);
        else _document.ResetReferencePaint(_sharedLibrary,index,ReferenceOwner);
        Refresh(index); if(_animationMode) EnterAnimation(false);
    }
}