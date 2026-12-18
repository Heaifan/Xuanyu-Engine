namespace XuanYu.Core.Xyl;

public sealed partial class XylCompiledCompositeModel
{
    private static void ValidateBindings(CompiledStep step, Dictionary<string, XylValue> defaults,
        Dictionary<Guid, CompiledStep> steps)
    {
        var parameters = step.Model.Parameters.ToDictionary(p => p.Name, StringComparer.Ordinal);
        var bound = new HashSet<string>(StringComparer.Ordinal);
        foreach (var binding in step.Definition.Bindings)
        {
            if (binding is null || string.IsNullOrWhiteSpace(binding.ParameterName))
                throw new XylModelException($"子模型 {step.Definition.Name} 的连接缺少参数名称。");
            if (!parameters.TryGetValue(binding.ParameterName, out var parameter))
                throw new XylModelException($"子模型 {step.Definition.Name} 未定义参数：{binding.ParameterName}");
            if (!bound.Add(binding.ParameterName))
                throw new XylModelException($"子模型 {step.Definition.Name} 重复连接参数：{binding.ParameterName}");
            var port = SourcePort(binding.Source, defaults, steps);
            if (parameter.DefaultValue.IsBoolean != port.IsBoolean)
                throw new XylModelException($"子模型 {step.Definition.Name} 参数类型不匹配：{binding.ParameterName}");
        }
    }

    private static XylModelPort[] CompilePorts(XylCompositeOutput[] outputs, HashSet<string> names,
        Dictionary<string, XylValue> defaults, Dictionary<Guid, CompiledStep> steps)
    {
        var ports = new XylModelPort[outputs.Length];
        for (int i = 0; i < outputs.Length; i++)
        {
            var output = outputs[i];
            if (output is null) throw new XylModelException("复合模型输出不能为空。");
            XylModelContract.RegisterName(output.Name, names);
            var source = SourcePort(output.Source, defaults, steps);
            ports[i] = new XylModelPort(output.Name, source.IsBoolean, output.Unit, output.Description);
        }
        return ports;
    }

    private static XylModelPort SourcePort(XylCompositeSource source,
        Dictionary<string, XylValue> defaults, Dictionary<Guid, CompiledStep> steps)
    {
        if (source is null || string.IsNullOrWhiteSpace(source.Name))
            throw new XylModelException("模型连接缺少来源名称。");
        if (source.StepId is not Guid id)
        {
            if (defaults.TryGetValue(source.Name, out var value))
                return new XylModelPort(source.Name, value.IsBoolean);
            throw new XylModelException($"未定义复合模型输入：{source.Name}");
        }
        if (!steps.TryGetValue(id, out var step))
            throw new XylModelException($"连接引用的子模型实例不存在：{id}");
        return step.Model.OutputPorts.FirstOrDefault(p => p.Name == source.Name) ??
            throw new XylModelException($"子模型 {step.Definition.Name} 未定义输出：{source.Name}");
    }
}