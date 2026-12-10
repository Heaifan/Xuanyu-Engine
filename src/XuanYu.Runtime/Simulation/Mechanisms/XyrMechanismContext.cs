using XuanYu.Core.Xyl;
using XuanYu.World;

namespace XuanYu.Runtime;

public readonly record struct XyrMechanismContext(
    XyrMechanismDefinition Definition, WorldScene World, long Tick, int TickRate,
    int? PeriodTicks, XyrRandomStream Random, XyrEventBus EventBus, XyrEventQueue EventQueue)
{
    public IReadOnlyDictionary<string, XylValue> Inputs => Definition.Inputs;
    public double ElapsedSeconds => (double)Tick / TickRate;
    public double? DeltaSeconds => PeriodTicks is int period ? (double)period / TickRate : null;

    public IReadOnlyList<Guid> QueryEntities(params string[] requiredComponents) =>
        World.QueryXysEntities(requiredComponents);

    public T ReadField<T>(Guid entity, string component, string field) =>
        World.GetXysValue<T>(entity, component, field);

    public void WriteField<T>(Guid entity, string component, string field, T value) =>
        World.SetXysValue(entity, component, field, value);

    public XylValue ReadValue(Guid entity, XyrXysValueBinding binding) => binding.Read(World, entity);

    public void WriteValue(Guid entity, XyrXysValueBinding binding, XylValue value) =>
        binding.Write(World, entity, value);

    public XylValue Evaluate(XylExpression expression, IReadOnlyDictionary<string, XylValue>? variables = null) =>
        expression.Evaluate(variables ?? Inputs);

    public XyrMechanismResult EvaluateModel(IXylExecutableModel model,
        IReadOnlyDictionary<string, XylValue>? parameters = null) => new(model.Evaluate(parameters));
}