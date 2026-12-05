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
        var defaults = CompileParameters(parameters, names);
        var compiled = CompileOutputs(outputs, names);
        var snapshot = definition with
        {
            Parameters = Array.AsReadOnly(parameters),
            Outputs = Array.AsReadOnly(outputs)
        };
        return new XylCompiledModel(snapshot, defaults, compiled);
    }

    private static Dictionary<string, XylValue> CompileParameters(
        XylModelParameter[] parameters, HashSet<string> names)
    {
        var defaults = new Dictionary<string, XylValue>(StringComparer.Ordinal);
        foreach (var parameter in parameters)
        {
            if (parameter is null) throw new XylModelException("参数定义不能为空。");
            RegisterName(parameter.Name, names);
            defaults.Add(parameter.Name, parameter.DefaultValue);
        }
        return defaults;
    }

    private static (XylModelOutput, XylExpression)[] CompileOutputs(
        XylModelOutput[] outputs, HashSet<string> names)
    {
        var compiled = new (XylModelOutput, XylExpression)[outputs.Length];
        for (int i = 0; i < outputs.Length; i++)
        {
            var output = outputs[i];
            if (output is null) throw new XylModelException("输出定义不能为空。");
            RegisterName(output.Name, names);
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

    private static void RegisterName(string name, HashSet<string> names)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new XylModelException("参数或输出名称不能为空。");
        // 使用现有语法识别标识符及保留常量，不另写一套命名规则。
        bool valid;
        try
        {
            valid = new XylParser(name).Parse() is XylVariable variable && variable.Name == name;
        }
        catch (XylException)
        {
            valid = false;
        }
        if (!valid) throw new XylModelException($"非法或保留的模型标识符：{name}");
        if (!names.Add(name)) throw new XylModelException($"重复的模型标识符：{name}");
    }
}