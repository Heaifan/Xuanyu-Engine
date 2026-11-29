using System.Numerics;
using System.Globalization;
using System.Text.RegularExpressions;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvPath
{
    private static readonly Regex Tokens = new(@"[+-]?(?:[0-9]+(?:\.[0-9]*)?|\.[0-9]+)(?:[eE][+-]?[0-9]+)?|[A-Za-z]|[ ,\t\r\n]+|.");
    private readonly List<Segment> _segments = [];
    private sealed record Segment(char Op, float[] Values);
    public static XyvPath Parse(string data)
    {
        var path = new XyvPath();
        var tokens = Tokens.Matches(data).Select(m=>m.Value).Where(t=>t.Trim(' ', ',', '\t','\r','\n').Length>0).ToArray();
        int i=0; char command='\0', previous='\0'; Vector2 current=default,start=default,control=default;
        float Next() => i<tokens.Length ? SvgMeshReader.ReadNumber(tokens[i++]) : throw new InvalidDataException("路径参数不足。");
        float Flag()
        {
            if(i>=tokens.Length || tokens[i][0] is not ('0' or '1')) throw new InvalidDataException("无效圆弧标志。");
            float value=tokens[i][0]-'0';
            if(tokens[i].Length==1) i++; else tokens[i]=tokens[i][1..];
            return value;
        }
        while(i<tokens.Length)
        {
            if(tokens[i].Length==1 && char.IsLetter(tokens[i][0])) command=tokens[i++][0];
            char op=char.ToUpperInvariant(command); bool relative=char.IsLower(command);
            Vector2 Point() => new Vector2(Next(),Next())+(relative?current:Vector2.Zero);
            if(path._segments.Count==0 && op!='M') throw new InvalidDataException("路径须以 M 开始。");
            switch(op)
            {
                case 'M': current=Point(); start=current; path.Add('M',current); command=relative?'l':'L'; break;
                case 'L': current=Point(); path.Add('L',current); break;
                case 'H': float x=Next(); current.X=relative?current.X+x:x; path.Add('L',current); break;
                case 'V': float y=Next(); current.Y=relative?current.Y+y:y; path.Add('L',current); break;
                case 'C': case 'S':
                    var a=op=='C'?Point():previous is 'C' or 'S'?2*current-control:current;
                    var b=Point(); var end=Point(); path.Add('C',a,b,end); current=end; control=b; break;
                case 'Q': case 'T':
                    var q=op=='Q'?Point():previous is 'Q' or 'T'?2*current-control:current;
                    var target=Point(); path.Add('Q',q,target); current=target; control=q; break;
                case 'A':
                    float rx=Next(),ry=Next(),angle=Next(),large=Flag(),sweep=Flag(); var dest=Point();
                    path._segments.Add(new('A',[rx,ry,angle,large,sweep,dest.X,dest.Y])); current=dest; break;
                case 'Z': path._segments.Add(new('Z',[])); current=start; command='\0'; break;
                default: throw new InvalidDataException($"不支持的路径命令：{command}。");
            }
            previous=op;
        }
        return path;
    }
    private void Add(char op,params Vector2[] points) => _segments.Add(new(op,points.SelectMany(p=>new[]{p.X,p.Y}).ToArray()));
    public override string ToString() => string.Join(" ",_segments.Select(s=>s.Op+ (s.Values.Length==0?"":" "+string.Join(" ",s.Values.Select(v=>v.ToString("R",CultureInfo.InvariantCulture))))));
}