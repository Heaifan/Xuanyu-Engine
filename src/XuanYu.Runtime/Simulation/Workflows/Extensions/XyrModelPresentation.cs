using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

public sealed record XyrModelPresentation(Guid AssetId, string Kind, string Description,
    IReadOnlyList<XylModelParameter> Inputs, IReadOnlyList<XylModelPort> Outputs,
    IReadOnlyList<string> Formulas, IReadOnlyList<string> References)
{
    public string? AssetPath { get; init; }
    public string FormulaSummary => Formulas.Count switch
    {
        0 => References.Count == 0 ? "无独立公式" : $"{Kind} · {References.Count} 项关系",
        1 => Formulas[0],
        _ => $"{Formulas[0]} · 共 {Formulas.Count} 条公式"
    };

    internal static XyrModelPresentation Create(Guid id, IXylExecutableModel model)
    {
        var (kind, description, formulas, references) = model switch
        {
            XylCompiledMathModel math => ("数学模型", math.Definition.Description,
                FormulaLines(math.Definition.Formulas), math.Definition.References
                    .Select(r => $"{r.Key} → 模型 {r.Value:D}").ToArray()),
            XylCompiledModel legacy => ("数学模型", legacy.Definition.Description,
                FormulaLines(legacy.Definition.Outputs), Array.Empty<string>()),
            XylCompiledCompositeModel composite => ("组合模型", composite.Definition.Description,
                CompositeFormulas(composite.Definition), CompositeReferences(composite.Definition)),
            _ => ("XYL 模型", "", Array.Empty<string>(), Array.Empty<string>())
        };
        return new(id, kind, description, Array.AsReadOnly(model.Parameters.ToArray()),
            Array.AsReadOnly(model.OutputPorts.ToArray()), Array.AsReadOnly(formulas), Array.AsReadOnly(references));
    }

    private static string[] FormulaLines(IEnumerable<XylModelOutput> formulas) =>
        formulas.Select(f => $"{f.Name} = {f.Expression}").ToArray();

    private static string[] CompositeFormulas(XylCompositeDefinition definition) => definition.Steps
        .Where(step => step.InlineFormula is not null)
        .SelectMany(step => FormulaLines(step.InlineFormula!.Outputs).Select(line => $"{step.Name} / {line}")).ToArray();

    private static string[] CompositeReferences(XylCompositeDefinition definition)
    {
        var names = definition.Steps.ToDictionary(step => step.Id, step => step.Name);
        string Source(XylCompositeSource source) => source.StepId is Guid id
            ? $"{names[id]}.{source.Name}" : $"模型输入.{source.Name}";
        var lines = new List<string>();
        foreach (var step in definition.Steps)
        {
            lines.Add(step.InlineFormula is null ? $"{step.Name} → 模型 {step.ModelId:D}" : $"{step.Name} · 自由公式");
            foreach (var binding in step.Bindings)
                lines.Add($"{step.Name}.{binding.ParameterName} ← {Source(binding.Source)}");
        }
        foreach (var output in definition.Outputs) lines.Add($"输出 {output.Name} ← {Source(output.Source)}");
        return lines.ToArray();
    }
}