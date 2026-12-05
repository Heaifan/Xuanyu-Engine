namespace XuanYu.Core.Xyl;

public sealed class XylModelException : Exception
{
    public string? OutputName { get; }
    public XylException? FormulaError => InnerException as XylException;

    public XylModelException(string message, string? outputName = null,
        XylException? formulaError = null) : base(message, formulaError)
    {
        OutputName = outputName;
    }
}