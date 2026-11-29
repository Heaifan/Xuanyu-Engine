using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Controls.Documents;

namespace XuanYu.Editor.UI;

internal static class XyvCodeLine
{
    private static readonly FontFamily CodeFont = new("Consolas");
    private static readonly IBrush Tag = new SolidColorBrush(Color.Parse("#184F9A"));
    private static readonly IBrush Attribute = new SolidColorBrush(Color.Parse("#8E4B16"));
    private static readonly IBrush Value = new SolidColorBrush(Color.Parse("#267342"));
    private static readonly IBrush Comment = new SolidColorBrush(Color.Parse("#778598"));
    private static readonly Regex Tokens = new("<!--.*?-->|</?[A-Za-z_:][\\w:.-]*|[A-Za-z_:][\\w:.-]*(?=\\s*=)|\"[^\"]*\"|'[^']*'|/?>",RegexOptions.CultureInvariant);

    public static Border Create(int number,string line,double height)
    {
        var text=new TextBlock { FontFamily=CodeFont, FontSize=12,
            Foreground=EditorTheme.TextMain, VerticalAlignment=VerticalAlignment.Top,
            TextWrapping=TextWrapping.Wrap, LineHeight=height };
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
        var numberText=new TextBlock { Text=number.ToString(), FontFamily=CodeFont, FontSize=11,
            Foreground=Comment, TextAlignment=TextAlignment.Right,
            Margin=new Thickness(0,0,4,0), VerticalAlignment=VerticalAlignment.Top, LineHeight=height };
        var row=new Grid { ColumnDefinitions=new("34,*") };
        Grid.SetColumn(text,1); row.Children.Add(numberText); row.Children.Add(text);
        return new Border { MinHeight=height, Child=row, Background=Brushes.Transparent };
    }
    private static void Add(TextBlock text,string content,IBrush brush)
    {
        if(content.Length>0) text.Inlines!.Add(new Run { Text=content, Foreground=brush });
    }
}