namespace XuanYu.Core.Xyl;

public sealed partial class XylCompiledModel
{
    public static XylCompiledModel Compile(XylModelDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (string.IsNullOrWhiteSpace(definition.Name))
            throw new XylModelException("模型名称不能为空。");
        if (definition.Parameters is null || definition.Outputs is null || definition.Outputs.Count == 0)
            throw new XylModelException("模型必须定义参数列表及至少一个输出。");
        var parameters = definition.Parameters.ToArray();
        var outputs = definition.Outputs.ToArray();
        var names = new HashSet<string>(StringComparer.Ordinal);
        var defaults = XylModelContract.CompileParameters(parameters, names);
        var compiled = CompileOutputs(outputs, names);
        var snapshot = definition with
        {
            Parameters = Array.AsReadOnly(parameters),
            Outputs = Array.AsReadOnly(outputs)
        };
        return new XylCompiledModel(snapshot, defaults, compiled);
    }

    private static (XylModelOutput, XylExpression)[] CompileOutputs(
        XylModelOutput[] outputs, HashSet<string> names)
    {
        var compiled = new (XylModelOutput, XylExpression)[outputs.Length];
        for (int i = 0; i < outputs.Length; i++)
        {
            var output = outputs[i];
            if (output is null) throw new XylModelException("输出定义不能为空。");
            XylModelContract.RegisterName(output.Name, names);
            if (string.IsNullOrWhiteSpace(output.Expression))
                throw new XylModelException($"输出表达式不能为空：{output.Name}", output.Name);
            try
            {
                compiled[i] = (output, XylExpression.Parse(output.Expression));
            }
            catch (XylException error)
            {
                throw new XylModelException($"输出 {output.Name}：{error.Message}", output.Name, error);
            }
        }
        return compiled;
    }
}