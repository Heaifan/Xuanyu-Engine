using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Controls.Documents;

namespace XuanYu.Editor.UI;

internal static class XyvCodeLine
{
    private static readonly IBrush Tag = EditorTheme.Accent;
    private static readonly IBrush Attribute = EditorTheme.TextMain;
    private static readonly IBrush Value = new SolidColorBrush(Color.Parse("#3B9461"));
    private static readonly IBrush Comment = EditorTheme.TextSub;
    private static readonly Regex Tokens = new("<!--.*?-->|</?[A-Za-z_:][\\w:.-]*|[A-Za-z_:][\\w:.-]*(?=\\s*=)|\"[^\"]*\"|'[^']*'|/?>",RegexOptions.CultureInvariant);

    public static Border Create(int number,string line,double height,int gutterWidth)
    {
        var text=new TextBlock { FontFamily=EditorCodeStyles.Font, FontSize=EditorCodeStyles.FontSize,
            Foreground=EditorTheme.TextMain, VerticalAlignment=VerticalAlignment.Top,
            TextWrapping=TextWrapping.Wrap, LineHeight=height, Margin=new Thickness(4,0,0,0) };
        int position=0;
        foreach(Match match in Tokens.Matches(line))
        {
            Add(text,line[position..match.Index],EditorTheme.TextMain);
            string token=match.Value;
            var brush=token.StartsWith("<!--",StringComparison.Ordinal)?Comment:
                token[0] is '"' or '\''?Value:token[0] is '<' or '>' or '/'?Tag:Attribute;
            Add(text,token,brush); position=match.Index+match.Length;
        }
        Add(text,line[position..],EditorTheme.TextMain);
        var numberText=new TextBlock { Text=EditorCodeStyles.Number(number), FontFamily=EditorCodeStyles.Font, FontSize=EditorCodeStyles.NumberSize,
            Foreground=Comment, TextAlignment=TextAlignment.Right,
            Margin=new Thickness(0,0,5,0), VerticalAlignment=VerticalAlignment.Top, LineHeight=height };
        var gutter=new Border { Background=EditorTheme.PanelHeaderBg, BorderBrush=EditorTheme.Border,
            BorderThickness=new Thickness(0,0,1,0), Child=numberText };
        var row=new Grid { ColumnDefinitions=new($"{gutterWidth},*") };
        Grid.SetColumn(text,1); row.Children.Add(gutter); row.Children.Add(text);
        return new Border { MinHeight=height, Child=row, Background=Brushes.Transparent };
    }
    private static void Add(TextBlock text,string content,IBrush brush)
    {
        if(content.Length>0) text.Inlines!.Add(new Run { Text=content, Foreground=brush });
    }
}