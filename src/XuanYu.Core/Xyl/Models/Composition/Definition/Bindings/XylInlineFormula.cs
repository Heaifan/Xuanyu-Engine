namespace XuanYu.Core.Xyl;

public static class XylInlineFormula
{
    public static XylModelDefinition Create(string name, XylModelOutput output,
        IReadOnlyList<XylModelParameter>? previous = null)
    {
        var defaults = (previous ?? []).ToDictionary(p => p.Name, StringComparer.Ordinal);
        var parameters = ReadDependencies(output).Select(variable =>
            defaults.TryGetValue(variable, out var existing) ? existing :
                new XylModelParameter(variable, XylValue.FromNumber(0))).ToArray();
        return new(name, parameters, [output]);
    }

    public static XylCompiledModel Compile(XylModelDefinition definition)
    {
        var model = XylCompiledModel.Compile(definition);
        if (model.Definition.Outputs.Count != 1)
            throw new XylModelException("自由公式节点必须且只能定义一个输出。");
        var dependencies = ReadDependencies(model.Definition.Outputs[0]);
        var parameters = model.Parameters.Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        if (!parameters.SetEquals(dependencies))
            throw new XylModelException("自由公式参数必须与表达式变量一致。" +
                $" 缺少：{string.Join(", ", dependencies.Where(d => !parameters.Contains(d)))}；" +
                $" 多余：{string.Join(", ", parameters.Except(dependencies, StringComparer.Ordinal))}。");
        return model;
    }

    private static IReadOnlyList<string> ReadDependencies(XylModelOutput output)
    {
        try { return XylExpressionDependencies.Read(output.Expression); }
        catch (XylException error)
        { throw new XylModelException($"输出 {output.Name}：{error.Message}", output.Name, error); }
    }
}