using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private void RefreshPaint(int index)
    {
        var doc=_document;
        bool selected=index>=0 && index<doc.Layers.Count;
        _fill.IsEnabled=_stroke.IsEnabled=_lineWidth.IsEnabled=selected;
        _fill.Content=PaintSwatch(selected?doc.PaintValue(index,"fill"):"—");
        _stroke.Content=PaintSwatch(selected?doc.PaintValue(index,"stroke"):"—");
        _lineWidth.Text=selected?doc.PaintValue(index,"stroke-width"):"";
    }
    private static Control PaintSwatch(string value)
    {
        IBrush brush=Brushes.Transparent;
        try { if(value!="none" && !value.StartsWith("url(") && value!="—") brush=new SolidColorBrush(Color.Parse(value)); }
        catch(FormatException) { }
        string label=value.StartsWith("url(")?"渐变/纹理":value=="none"?"无颜色":value;
        return new StackPanel { Orientation=Orientation.Horizontal,Spacing=3,Children={
            new Border { Width=18,Height=15,Background=brush,BorderBrush=EditorTheme.Border,BorderThickness=new Thickness(1) },
            new TextBlock { Text=label,FontSize=10,VerticalAlignment=VerticalAlignment.Center } } };
    }
    private void ApplyPaint(string name,string value)
    {
        var id=_layers.SelectedId; PrepareEdit(); int index=_document.IndexOf(id);
        if(index<0) throw new InvalidOperationException("请选择图层。");
        _document.SetPaintValue(index,name,value); Refresh(index);
    }
    private void OpenPaintPalette(Button target,string name)
    {
        PrepareEdit(); if(_layers.SelectedIndex<0) throw new InvalidOperationException("请选择图层。");
        string current=_document.PaintValue(_layers.SelectedIndex,name);
        var body=new StackPanel { Width=252,Spacing=5 };
        var flyout=new Flyout { Content=body };
        var board=new WrapPanel { Width=252 };
        void Choose(string value) { flyout.Hide(); Run(()=>ApplyPaint(name,value)); }
        foreach(string color in PaletteColors())
        {
            var tile=new Button { Width=23,Height=23,MinHeight=0,MinWidth=0,Padding=new Thickness(0),Margin=new Thickness(.6),
                Background=new SolidColorBrush(Color.Parse(color)),BorderBrush=EditorTheme.Border,BorderThickness=new Thickness(1) };
            ToolTip.SetTip(tile,color); tile.Click+=(_,_)=>Choose(color); board.Children.Add(tile);
        }
        body.Children.Add(board);
        var hex=new TextBox { Text=current,PlaceholderText="#RRGGBB",FontSize=12 };
        var error=new TextBlock { FontSize=11,Foreground=Brushes.IndianRed };
        var actions=new StackPanel { Orientation=Orientation.Horizontal,Spacing=5 };
        var apply=new Button { Content="应用 HEX" }; var none=new Button { Content="无颜色" };
        apply.Click+=(_,_)=>
        {
            string value=(hex.Text??"").Trim();
            if(value.Length!=7 || value[0]!='#' || !value.Skip(1).All(Uri.IsHexDigit)) { error.Text="请输入 #RRGGBB。"; return; }
            Choose(value);
        };
        none.Click+=(_,_)=>Choose("none"); actions.Children.Add(apply); actions.Children.Add(none);
        body.Children.Add(hex); body.Children.Add(actions); body.Children.Add(error); flyout.ShowAt(target);
    }
    private static IEnumerable<string> PaletteColors()
    {
        for(int i=0;i<10;i++) { int g=(int)Math.Round(i*255.0/9); yield return $"#{g:X2}{g:X2}{g:X2}"; }
        foreach(var (s,v) in new[]{(.30,1.0),(.60,1.0),(1.0,1.0),(.85,.75),(.80,.48)})
            for(int i=0;i<10;i++)
            {
                double h=i*6.0/10,c=v*s,x=c*(1-Math.Abs(h%2-1)),m=v-c;
                var (r,g,b)=(int)h switch {0=>(c,x,0d),1=>(x,c,0d),2=>(0d,c,x),3=>(0d,x,c),4=>(x,0d,c),_=>(c,0d,x)};
                int B(double n)=>(int)Math.Round((n+m)*255);
                yield return $"#{B(r):X2}{B(g):X2}{B(b):X2}";
            }
    }
}