namespace XuanYu.Core.Xyl;

public static class XylExperimentBindings
{
    public static IReadOnlyDictionary<string, XylValue> Resolve(
        XylExperimentObjects objects, IReadOnlyList<XylParameterBinding> bindings)
    {
        ArgumentNullException.ThrowIfNull(objects);
        ArgumentNullException.ThrowIfNull(bindings);
        var values = new Dictionary<string, XylValue>(StringComparer.Ordinal);
        foreach (var binding in bindings)
        {
            ValidateBinding(binding);
            if (!values.TryAdd(binding.ParameterName, ReadProperty(objects, binding)))
                throw new XylModelException($"重复绑定模型参数：{binding.ParameterName}");
        }
        return values;
    }

    private static void ValidateBinding(XylParameterBinding binding)
    {
        ArgumentNullException.ThrowIfNull(binding);
        if (string.IsNullOrWhiteSpace(binding.ParameterName))
            throw new XylModelException("绑定参数名称不能为空。");
    }

    private static XylValue ReadProperty(XylExperimentObjects objects, XylParameterBinding binding)
    {
        XylExperimentObject item;
        try { item = objects.Get(binding.ObjectId); }
        catch (KeyNotFoundException)
        {
            throw new XylModelException($"参数 {binding.ParameterName} 的实验对象不存在：{binding.ObjectId}");
        }
        foreach (var property in item.Properties)
            if (property.Id == binding.PropertyId) return property.Value;
        throw new XylModelException($"参数 {binding.ParameterName} 的实验属性不存在：{binding.PropertyId}");
    }
}