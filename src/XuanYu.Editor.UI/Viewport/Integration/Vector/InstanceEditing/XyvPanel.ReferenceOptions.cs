using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.UI.Right;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly CheckBox _fixedWidth=new(){Content="缩放时保持线宽"};
    private readonly ComboBox _clipTarget=new(){HorizontalAlignment=HorizontalAlignment.Stretch};
    private readonly TextBox _clockSpeed=new(){Text="1"},_clockDelay=new(){Text="0"};
    private sealed record ClipChoice(int Index,string Label) { public override string ToString()=>Label; }
    private Control BuildReferenceOptions()
    {
        var body=new StackPanel { Spacing=4 };
        body.Children.Add(_fixedWidth);
        var width=new WrapPanel(); Add(width,"应用线宽模式",ApplyWidthMode); body.Children.Add(width);
        var form=RightRepresentationEditor.FormBody();
        form.Children.Add(RightRepresentationEditor.Field("裁剪对象",_clipTarget));
        form.Children.Add(RightRepresentationEditor.Field("动画倍速",_clockSpeed));
        form.Children.Add(RightRepresentationEditor.Field("开始延迟(s)",_clockDelay));
        body.Children.Add(form);
        var actions=new WrapPanel(); Add(actions,"设置裁剪",()=>ApplyClip(false)); Add(actions,"解除裁剪",()=>ApplyClip(true));
        Add(actions,"应用时序",ApplyClock); body.Children.Add(actions); return body;
    }
    private void RefreshReferenceOptions(int index)
    {
        _fixedWidth.IsChecked=_document.ReferenceFixedStroke(index);
        var tree=_document.Tree;
        var choices=tree.Where(t=>t.Index!=index && t.Parent==tree[index].Parent && _document.ReferenceId(t.Index) is not null)
            .Select(t=>new ClipChoice(t.Index,t.Label)).ToArray();
        _clipTarget.ItemsSource=choices;
        string? current=_document.ReferenceClip(index);
        _clipTarget.SelectedItem=choices.FirstOrDefault(c=>current is not null && current=="#"+_document.ClipObjectKey(c.Index));
        var (speed,delay)=_document.ReferenceClock(index);
        _clockSpeed.Text=FormattableString.Invariant($"{speed:R}"); _clockDelay.Text=FormattableString.Invariant($"{delay:R}");
    }
    private void ChooseReferenceClip()
    {
        int index=_layers.SelectedIndex; if(index<0) throw new InvalidOperationException("请选择引用图层。");
        _paintGroup?.SetExpanded(true); RefreshReferenceOptions(index); _clipTarget.Focus(); _clipTarget.IsDropDownOpen=true;
    }
    private void ApplyWidthMode()
    {
        var ids=_layers.SelectedIds; var flag=_fixedWidth.IsChecked==true;
        PrepareSourceEdit(); if(_animationMode) PauseAnimation();
        var indices=ids.Select(_document.IndexOf).Where(i=>i>=0).ToArray();
        _document.SetReferenceStrokeSpace(_sharedLibrary,indices,flag,ReferenceOwner);
        Refresh(indices[0]); if(_animationMode) EnterAnimation(false); _layers.SelectIds(ids);
    }
    private void ApplyClip(bool release)
    {
        var id=_layers.SelectedId;
        var mask=_clipTarget.SelectedItem is ClipChoice choice?_document.Tree[choice.Index].Id:Guid.Empty;
        PrepareSourceEdit(); if(_animationMode) PauseAnimation(); int index=_document.IndexOf(id);
        if(index<0||(!release&&mask==Guid.Empty)) throw new InvalidOperationException("请选择裁剪对象。");
        _document.SetReferenceClip(index,release?null:_document.IndexOf(mask));
        Refresh(index); if(_animationMode) EnterAnimation(false);
    }
    private void ApplyClock()
    {
        if(!TransformNumber.TryParse(_clockSpeed.Text,out float speed)||!TransformNumber.TryParse(_clockDelay.Text,out float delay))
            throw new InvalidOperationException("请输入有效倍速及延迟。");
        var id=_layers.SelectedId; PrepareSourceEdit(); if(_animationMode) PauseAnimation(); int index=_document.IndexOf(id);
        if(index<0) throw new InvalidOperationException("请选择引用图层。");
        _document.SetReferenceClock(_sharedLibrary,index,speed,delay,ReferenceOwner);
        Refresh(index); if(_animationMode) EnterAnimation(false);
    }
}