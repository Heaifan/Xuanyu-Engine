namespace XuanYu.Runtime;

public sealed partial class SimulationSession
{
    private XyrRandomService? _random;
    public XyrRandomService Random => _random ??
        throw new InvalidOperationException("模拟尚未启动。");
}