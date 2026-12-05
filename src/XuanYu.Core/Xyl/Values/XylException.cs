namespace XuanYu.Core.Xyl;

public sealed class XylException : Exception
{
    public int Position { get; }

    public XylException(string message, int position) : base(message)
    {
        Position = position;
    }

    public XylSourceLocation? GetLocation(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (Position < 0 || Position > source.Length) return null;
        int line = 1, column = 1;
        for (int i = 0; i < Position; i++)
        {
            if (source[i] is '\r' or '\n')
            {
                if (source[i] == '\r' && i + 1 < Position && source[i + 1] == '\n') i++;
                line++;
                column = 1;
            }
            else column++;
        }
        return new XylSourceLocation(line, column);
    }
}