namespace XuanYu.Core.Xyl;

public sealed partial class XylCompiledMathModel
{
    private static Dictionary<string, IXylExecutableModel> ResolveModels(IReadOnlyDictionary<string, Guid> references,
        Func<Guid, IXylExecutableModel?>? resolveModel)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        var builtins = XylFormulaCatalog.Functions.Select(f => f.Name).ToHashSet(StringComparer.Ordinal);
        var models = new Dictionary<string, IXylExecutableModel>(StringComparer.Ordinal);
        var resolved = new Dictionary<Guid, IXylExecutableModel>();
        foreach (var (alias, id) in references)
        {
            XylModelContract.RegisterName(alias, names);
            if (builtins.Contains(alias)) throw new XylModelException($"模型引用别名与数学函数冲突：{alias}");
            if (id == Guid.Empty) throw new XylModelException($"模型引用 GUID 不能为空：{alias}");
            if (!resolved.TryGetValue(id, out var model))
            {
                model = resolveModel?.Invoke(id) ?? throw new XylModelException($"引用的模型不存在：{alias} / {id:D}");
                resolved.Add(id, model);
            }
            models.Add(alias, model);
        }
        return models;
    }

    private static XylModelPort[] CompilePorts(string[] outputs, XylModelParameter[] inputs, XylModelOutput[] formulas)
    {
        var ports = inputs.Select(p => new XylModelPort(p.Name, p.DefaultValue.IsBoolean, p.Unit, p.Description))
            .Concat(formulas.Select(f => new XylModelPort(f.Name, f.IsBoolean, f.Unit, f.Description)))
            .ToDictionary(p => p.Name, StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        return outputs.Select(name =>
        {
            if (!ports.TryGetValue(name, out var port)) throw new XylModelException($"未定义模型输出：{name}");
            if (!seen.Add(name)) throw new XylModelException($"重复的模型输出：{name}");
            return port;
        }).ToArray();
    }
}