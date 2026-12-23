using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private void OpenCanvasSize()
    {
        PrepareSourceEdit(); if (_animationMode) PauseAnimation();
        var box = _document.ViewBox;
        var panel = new StackPanel { Spacing=6, Width=310 };
        var values = new double[] { box.X, box.Y, box.Width, box.Height };
        var names = new[] { "原点 X", "原点 Y", "宽度", "高度" };
        var inputs = new TextBox[4];
        var preset=new ComboBox { ItemsSource=new[]{"自定义","A4 横版 · 297 × 210","A4 竖版 · 210 × 297"},SelectedIndex=0,
            HorizontalAlignment=HorizontalAlignment.Stretch };
        panel.Children.Add(preset);
        for (int i=0;i<inputs.Length;i++)
        {
            inputs[i]=new TextBox { Text=values[i].ToString("R",CultureInfo.InvariantCulture) };
            var row=new Grid { ColumnDefinitions=new("80,*") };
            Place(row,Hint(names[i]),0); Place(row,inputs[i],0,1); panel.Children.Add(row);
        }
        preset.SelectionChanged+=(_,_)=>
        {
            if(preset.SelectedIndex<=0) return;
            bool landscape=preset.SelectedIndex==1;
            inputs[2].Text=(landscape?XyvDocument.A4LandscapeWidth:XyvDocument.A4LandscapeHeight).ToString(CultureInfo.InvariantCulture);
            inputs[3].Text=(landscape?XyvDocument.A4LandscapeHeight:XyvDocument.A4LandscapeWidth).ToString(CultureInfo.InvariantCulture);
        };
        var note=Hint("尺寸为 SVG 用户单位；画布变化不缩放图形。"); panel.Children.Add(note);
        var fit=new Button { Content="采用当前工作画布范围" }; StyleButton(fit); panel.Children.Add(fit);
        var apply=new Button { Content="应用尺寸" }; StyleButton(apply); TopToolRow.Paint(apply,true);
        var cancel=new Button { Content="取消" }; StyleButton(cancel);
        var footer=new StackPanel { Orientation=Orientation.Horizontal,Spacing=6,HorizontalAlignment=HorizontalAlignment.Right,Children={cancel,apply} };
        var dialog=new CenteredEditorDialog { Title="画布尺寸",Content=panel,Footer=footer };
        void Commit(float[] size)
        {
            PrepareSourceEdit(); var layer=_layers.SelectedId;
            if(_document.SetCanvasSize(size[0],size[1],size[2],size[3]))
            { Refresh(_document.IndexOf(layer)); if(_animationMode) EnterAnimation(false); _canvas.FitAll(); }
            dialog.Hide();
        }
        cancel.Click+=(_,_)=>dialog.Hide();
        apply.Click+=(_,_)=>Run(()=>
        {
            var size=new float[4];
            for(int i=0;i<size.Length;i++)
                if(!float.TryParse(inputs[i].Text,NumberStyles.Float,CultureInfo.InvariantCulture,out size[i]) || !float.IsFinite(size[i]))
                { note.Text="请输入有效数字。"; return; }
            if(size[2]<=0||size[3]<=0) { note.Text="宽高必须为正数。"; return; }
            Commit(size);
        });
        fit.Click+=(_,_)=>Run(()=>
        { var area=_canvas.WorkspaceBounds; Commit([(float)area.X,(float)area.Y,(float)area.Width,(float)area.Height]); });
        dialog.ShowAt(_viewCommands.Children.OfType<Button>().First(b=>object.Equals(b.Content,"尺寸")));
    }
}