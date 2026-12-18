using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public static class XylMathReferenceInsertion
{
    public static XylMathModelDefinition Add(XylMathModelDefinition definition, Guid assetId, IXylExecutableModel model, string? preferredName = null)
    {
        if (model.OutputPorts.Count != 1) throw new XylModelException("直接调用的模型必须恰好有一个公开输出。");
        var references = new Dictionary<string, Guid>(definition.References, StringComparer.Ordinal);
        string? alias = references.FirstOrDefault(p => p.Value == assetId).Key;
        if (alias is null)
        {
            alias = ChooseAlias(references, preferredName); references.Add(alias, assetId);
        }
        var names = definition.Inputs.Select(p => p.Name).Concat(definition.Formulas.Select(f => f.Name)).ToHashSet(StringComparer.Ordinal);
        int index = 1;
        while (names.Contains("r" + index)) index++;
        var port = model.OutputPorts[0];
        var formula = new XylModelOutput("r" + index, alias + "()", port.IsBoolean, port.Unit, port.Description);
        return definition with { References = references, Formulas = [..definition.Formulas, formula] };
    }
    private static string ChooseAlias(IReadOnlyDictionary<string, Guid> references, string? preferredName)
    {
        var reserved = XylFormulaCatalog.Functions.Select(f => f.Name).ToHashSet(StringComparer.Ordinal);
        if (preferredName is not null && IsIdentifier(preferredName) && !reserved.Contains(preferredName))
        {
            string alias = preferredName; int i = 2;
            while (references.ContainsKey(alias)) alias = preferredName + "_" + i++;
            return alias;
        }
        int index = 1;
        while (references.ContainsKey("Model" + index)) index++;
        return "Model" + index;
    }
    private static bool IsIdentifier(string name)
    {
        try
        {
            var variables = XylExpressionDependencies.Read(name);
            return variables.Count == 1 && variables[0] == name;
        }
        catch (XylException) { return false; }
    }
}