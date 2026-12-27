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
        _lineWidth.IsReadOnly=!selected;
        _fill.Content=PaintSwatch(selected?doc.ReferencePaintValue(index,"fill"):"—");
        _stroke.Content=PaintSwatch(selected?doc.ReferencePaintValue(index,"stroke"):"—");
        _lineWidth.Text=selected?doc.ReferencePaintValue(index,"stroke-width"):"";
        string tip="线宽为 SVG 用户单位，不是屏幕像素；视图缩放不改变源码。";
        RefreshInstanceControls(index,selected);
        if(selected && doc.ReferenceId(index) is not null) tip=doc.ReferenceFixedStroke(index)?"固定线宽：组合文档单位。":"源坐标线宽：随对象缩放。";
        if(selected && doc.ReferenceId(index) is null && doc.PaintValue(index,"stroke")!="none")
        {
            var (min,max)=doc.DocumentStrokeWidth(index);
            tip+=$" 文档实际线宽：{min:G5}"+(Math.Abs(max-min)<1e-5?"":$"–{max:G5}")+"。";
        }
        ToolTip.SetTip(_lineWidth,tip);
    }
    private static Control PaintSwatch(string value)
    {
        IBrush brush=Brushes.Transparent;
        try { if(value!="none" && !value.StartsWith("url(") && value!="—") brush=new SolidColorBrush(Color.Parse(value)); }
        catch(FormatException) { }
        string label=value.StartsWith("url(")?"渐变/纹理":value=="none"?"无颜色":value;
        return new StackPanel { Orientation=Orientation.Horizontal,Spacing=EditorSpacing.Xs,Children={
            new Border { Width=18,Height=15,Background=brush,BorderBrush=EditorTheme.Border,BorderThickness=new Thickness(1) },
            new TextBlock { Text=label,FontSize=10,VerticalAlignment=VerticalAlignment.Center } } };
    }
    private void ApplyPaint(string name,string value)
    {
        var id=_layers.SelectedId; var ids=_layers.SelectedIds; PrepareSourceEdit(); if(_animationMode) PauseAnimation(); int index=_document.IndexOf(id);
        if(index<0) throw new InvalidOperationException("请选择图层。");
        var selected=ids.Select(_document.IndexOf).Where(i=>i>=0).ToArray();
        if(_document.ReferenceId(index) is not null) _document.SetReferencePaint(_sharedLibrary,selected,name,value,ReferenceOwner);
        else _document.SetPaintValue(index,name,value);
        Refresh(index); if(_animationMode) EnterAnimation(false); if(ids.Length>1) _layers.SelectIds(ids);
    }
    private void OpenPaintPalette(Button target,string name)
    {
        PrepareSourceEdit(); if(_animationMode) PauseAnimation(); if(_layers.SelectedIndex<0) throw new InvalidOperationException("请选择图层。");
        string current=_document.ReferencePaintValue(_layers.SelectedIndex,name);
        var body=new StackPanel { Width=252,Spacing=EditorSpacing.Sm };
        var flyout=new CenteredEditorDialog { Title=name=="fill"?"填充颜色":"描边颜色", Content=body };
        var board=new WrapPanel { Width=252 };
        void Choose(string value) { flyout.Hide(); Run(()=>ApplyPaint(name,value)); }
        foreach(string color in PaletteColors())
        {
            var tile=new Button { Width=23,Height=23,MinHeight=0,MinWidth=0,Padding=new Thickness(0),Margin=new Thickness(EditorSpacing.Micro),
                Background=new SolidColorBrush(Color.Parse(color)),BorderBrush=EditorTheme.Border,BorderThickness=new Thickness(1) };
            ToolTip.SetTip(tile,color); tile.Click+=(_,_)=>Choose(color); board.Children.Add(tile);
        }
        body.Children.Add(board);
        var hex=new TextBox { Text=current,PlaceholderText="#RRGGBB",FontSize=12 };
        var error=new TextBlock { FontSize=11,Foreground=Brushes.IndianRed };
        var actions=new StackPanel { Orientation=Orientation.Horizontal,Spacing=EditorSpacing.Sm };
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