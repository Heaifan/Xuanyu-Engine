using System.Globalization;
using System.Text.RegularExpressions;

namespace XuanYu.Editor.Xyv;

internal sealed class XyvPathMorph
{
    private static readonly Regex Token = new(@"\G[\s,]*([A-Za-z]|[+-]?(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][+-]?\d+)?)");
    private readonly char[] _commands;
    private XyvPathMorph(char[] commands) => _commands = commands;
    internal IReadOnlyList<char> Commands => _commands;

    internal static (XyvPathMorph Shape, double[] Values) Read(string text)
    {
        List<char> commands = []; List<double> values = [];
        int remaining = 0, offset = 0;
        while (offset < text.Length && !string.IsNullOrWhiteSpace(text[offset..]))
        {
            var match = Token.Match(text, offset);
            if (!match.Success) throw new InvalidDataException("无效 SVG 动画路径。");
            string token = match.Groups[1].Value; offset += match.Length;
            if (token.Length == 1 && char.IsLetter(token[0]))
            {
                if (remaining != 0) throw new InvalidDataException("SVG 动画路径缺少坐标。");
                char command = token[0];
                remaining = Arity(command); commands.Add(command);
            }
            else
            {
                if (remaining == 0) throw new InvalidDataException("动画路径需要显式命令。");
                values.Add(XyvTrackValues.Number(token)); remaining--;
            }
        }
        if (remaining != 0 || commands.Count == 0 || commands[0] != 'M')
            throw new InvalidDataException("动画路径需要完整的 M 起点及坐标。");
        return (new(commands.ToArray()), values.ToArray());
    }

    internal double[] ReadMatching(string text)
    {
        var (shape, values) = Read(text);
        if (!_commands.SequenceEqual(shape._commands)) throw new InvalidDataException("路径形变要求每帧命令拓扑完全一致。");
        return values;
    }

    internal string Format(double[] values)
    {
        int index = 0;
        return string.Join(" ", _commands.Select(command =>
        {
            int n = Arity(command);
            string coordinates = string.Join(" ", values.Skip(index).Take(n).Select(v => v.ToString("G17", CultureInfo.InvariantCulture)));
            index += n;
            return n == 0 ? command.ToString() : $"{command} {coordinates}";
        }));
    }

    private static int Arity(char command) => command switch
    {
        'M' or 'L' => 2, 'Q' => 4, 'C' => 6, 'Z' => 0,
        _ => throw new InvalidDataException($"动画路径暂不支持命令 {command}，请使用显式绝对 M/L/Q/C/Z。")
    };
}