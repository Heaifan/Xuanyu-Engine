namespace XuanYu.Core.Xyl;

internal static class XylModelContract
{
    internal static Dictionary<string, XylValue> CompileParameters(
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

    internal static IReadOnlyDictionary<string, XylValue> BindParameters(
        Dictionary<string, XylValue> defaults, IReadOnlyDictionary<string, XylValue>? overrides)
    {
        if (overrides is null || overrides.Count == 0) return defaults;
        var variables = new Dictionary<string, XylValue>(defaults, StringComparer.Ordinal);
        foreach (var (name, value) in overrides)
        {
            if (!defaults.TryGetValue(name, out var original))
                throw new XylModelException($"未定义模型参数：{name}");
            if (value.IsBoolean != original.IsBoolean)
                throw new XylModelException($"模型参数类型不匹配：{name}");
            variables[name] = value;
        }
        return variables;
    }

    internal static void RegisterName(string name, HashSet<string> names)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new XylModelException("参数或输出名称不能为空。");
        // 沿用现有表达式语法及保留常量规则。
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