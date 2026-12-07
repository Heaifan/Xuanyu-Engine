using System.Collections.ObjectModel;

namespace XuanYu.Core.Xyl;

public sealed partial class XylCompiledMathModel
{
    public static XylCompiledMathModel Compile(XylMathModelDefinition definition,
        Func<Guid, IXylExecutableModel?>? resolveModel = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (string.IsNullOrWhiteSpace(definition.Name)) throw new XylModelException("模型名称不能为空。");
        if (definition.Outputs.Count == 0) throw new XylModelException("模型至少需要一个输出。");
        var names = new HashSet<string>(StringComparer.Ordinal);
        var inputs = definition.Inputs.ToArray();
        var defaults = XylModelContract.CompileParameters(inputs, names);
        var formulas = definition.Formulas.ToArray();
        foreach (var formula in formulas) XylModelContract.RegisterName(formula.Name, names);
        var references = new Dictionary<string, Guid>(definition.References, StringComparer.Ordinal);
        var models = ResolveModels(references, resolveModel);
        var compiled = formulas.ToDictionary(f => f.Name, f => CompileFormula(f, names, models), StringComparer.Ordinal);
        var ordered = XylDependencyOrder.Sort(compiled,
            f => f.Dependencies.Where(compiled.ContainsKey), f => $"检测到公式循环依赖：{f.Definition.Name}");
        var outputs = definition.Outputs.ToArray();
        var ports = CompilePorts(outputs, inputs, formulas);
        var snapshot = definition with
        {
            Inputs = Array.AsReadOnly(inputs), Formulas = Array.AsReadOnly(formulas),
            Outputs = Array.AsReadOnly(outputs), References = new ReadOnlyDictionary<string, Guid>(references)
        };
        return new(snapshot, defaults, ordered, models, ports);
    }

    private static Formula CompileFormula(XylModelOutput formula, HashSet<string> names,
        IReadOnlyDictionary<string, IXylExecutableModel> models)
    {
        try
        {
            var expression = XylExpression.Parse(formula.Expression);
            var dependencies = XylExpressionDependencies.Read(expression.Root);
            foreach (string name in dependencies)
                if (!names.Contains(name)) throw new XylModelException($"公式 {formula.Name} 未定义变量：{name}", formula.Name);
            XylExpressionDependencies.Walk(expression.Root, node =>
            {
                if (node is not XylCall call) return;
                if (models.TryGetValue(call.Name, out var model)) XylModelFunction.Validate(call, model);
                else XylFunctions.RequireArity(call, XylFormulaCatalog.Arity(call));
            });
            return new(formula, expression, dependencies);
        }
        catch (XylException error)
        { throw new XylModelException($"公式 {formula.Name}：{error.Message}", formula.Name, error); }
    }
}