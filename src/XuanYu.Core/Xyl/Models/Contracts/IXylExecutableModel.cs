namespace XuanYu.Core.Xyl;

public interface IXylExecutableModel
{
    IReadOnlyList<XylModelParameter> Parameters { get; }
    IReadOnlyList<XylModelPort> OutputPorts { get; }
    IReadOnlyDictionary<string, XylValue> Evaluate(
        IReadOnlyDictionary<string, XylValue>? overrides = null);
}