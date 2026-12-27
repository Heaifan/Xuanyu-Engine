using System.Globalization;
using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.UI.Right;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly TextBox _opacity = new();
    private readonly TextBox[] _transformNumbers = [new(),new(),new(),new(),new()];
    private readonly StackPanel _transformFields = new() { Spacing=EditorSpacing.Micro };
    private readonly TextBlock _noTransform = Hint("当前图层没有可用轴心；显示图层后再编辑变换。");

    private Control BuildTransformFields()
    {
        var form = RightRepresentationEditor.FormBody();
        form.Children.Add(Hint("位置 · 文档轴心"));
        string[] labels = ["X","Y","旋转","缩放 X","缩放 Y"];
        for (int i=0;i<labels.Length;i++)
        {
            var field = (XyvTransformField)i;
            var input = _transformNumbers[i];
            form.Children.Add(InspectorField(labels[i], NumericInspectorInput(input, value => ApplyInspectorTransform(field, value), i == 2 ? 1m : 0.1m, i == 2 ? "°" : "")));
            WireInspectorNumber(input,value=>ApplyInspectorTransform(field,value));
        }
        ToolTip.SetTip(_transformNumbers[2],"局部 SVG 矩阵角度；以当前轴心旋转。");
        ToolTip.SetTip(_transformNumbers[3],"局部矩阵缩放；直接改变图元宽高不计入此数值。");
        ToolTip.SetTip(_transformNumbers[4],"局部矩阵缩放；负值表示镜像。");
        _transformFields.Children.Add(form);
        var body = new StackPanel { Children = { _noTransform,_transformFields } };
        return body;
    }

    private Control NumericInspectorInput(TextBox input, Action<float> apply, decimal step, string unit = "") =>
        EditorNumericInput.Wrap(input, direction => EditorNumericSteps.Float(input, (float)step, direction), unit, () => Run(() =>
        {
            if (!TransformNumber.TryParse(input.Text, out float value))
                throw new InvalidOperationException("请输入有效数字。");
            apply(value);
        }));

    private void WireInspectorNumber(TextBox input,Action<float> apply)
    {
        input.KeyDown += (_,e) =>
        {
            if (e.Key == Key.Escape) { RestoreInspectorNumbers(); e.Handled=true; return; }
            if (e.Key != Key.Enter) return;
            e.Handled=true;
            if (Equals(input.Text,input.Tag)) return;
            Run(() =>
            {
                if (!TransformNumber.TryParse(input.Text,out float value)) throw new InvalidOperationException("请输入有效数字。");
                apply(value);
            });
        };
        input.LostFocus += (_,_)=>RestoreInspectorNumbers();
        ToolTip.SetTip(input,"输入数值后按 Enter 提交；Esc 取消。");
    }

    private void RestoreInspectorNumbers()
    {
        int index = _layers.SelectedIndex;
        if (index>=0 && index<_document.Layers.Count) RefreshNumericInspector(index);
    }

    private void RefreshNumericInspector(int index)
    {
        var value = _document.InspectorTransform(index);
        _transformFields.IsVisible=value is not null; _noTransform.IsVisible=value is null;
        if (value is { } t)
        {
            float[] values = [(float)t.Position.X,(float)t.Position.Y,t.Degrees,t.ScaleX,t.ScaleY];
            for(int i=0;i<values.Length;i++) SetInspectorText(_transformNumbers[i],TransformNumber.Display(values[i]));
        }
        SetInspectorText(_opacity,TransformNumber.Display(_document.LayerOpacity(index)*100));
        SetInspectorText(_lineWidth,_document.ReferencePaintValue(index,"stroke-width"));
    }

    private static void SetInspectorText(TextBox input,string text)
    { input.Text=text; input.Tag=text; }

    private void ApplyInspectorTransform(XyvTransformField field,float value) => Selected(i=>
    { _document.SetInspectorTransform(i,field,value); return i; });

    private void ApplyInspectorWidth(float value)
    {
        if(value<0) throw new InvalidOperationException("线宽必须为非负数。");
        ApplyPaint("stroke-width",value.ToString(CultureInfo.InvariantCulture));
    }

    private void ApplyInspectorOpacity(float value)
    {
        if(value is <0 or >100) throw new InvalidOperationException("不透明度范围为 0～100%。");
        Selected(i=> { _document.SetPaintValue(i,"opacity",(value/100).ToString(CultureInfo.InvariantCulture)); return i; });
    }
}