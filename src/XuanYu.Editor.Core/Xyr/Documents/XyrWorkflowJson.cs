using System.Text.Json;
using System.Text.Json.Serialization;
using XuanYu.Runtime;

namespace XuanYu.Editor.Xyr;

public static class XyrWorkflowJson
{
    private sealed record Document(int Version, IReadOnlyList<XyrWorkflowStep> Steps);
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        RespectRequiredConstructorParameters = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static string Serialize(IReadOnlyList<XyrWorkflowStep> steps) =>
        Serialize(steps, XyrWorkflowRegistry.CreateDefault());

    public static string Serialize(IReadOnlyList<XyrWorkflowStep> steps, XyrWorkflowRegistry registry)
    {
        XyrWorkflowCompiler.Compile(steps, registry);
        return SerializeDraft(steps);
    }

    public static string SerializeDraft(IReadOnlyList<XyrWorkflowStep> steps) =>
        JsonSerializer.Serialize(new Document(1, steps), Options);

    public static IReadOnlyList<XyrWorkflowStep> Deserialize(string source) =>
        Deserialize(source, XyrWorkflowRegistry.CreateDefault());

    public static IReadOnlyList<XyrWorkflowStep> Deserialize(string source, XyrWorkflowRegistry registry)
    {
        var steps = ReadDraft(source);
        XyrWorkflowCompiler.Compile(steps, registry);
        return steps;
    }

    internal static IReadOnlyList<XyrWorkflowStep> ReadDraft(string source)
    {
        var document = JsonSerializer.Deserialize<Document>(source, Options)
            ?? throw new InvalidDataException("缺少 XYR 机制文档。");
        if (document.Version != 1 || document.Steps is null)
            throw new InvalidDataException("不支持的 XYR 机制版本或缺少指令列表。");
        return Array.AsReadOnly(document.Steps.Select(Freeze).ToArray());
    }

    private static XyrWorkflowStep Freeze(XyrWorkflowStep step)
    {
        if (step is null || step.InstructionId is null || step.Arguments is null)
            throw new InvalidDataException("XYR 指令缺少必要字段。");
        return step with
        {
            Arguments = new System.Collections.ObjectModel.ReadOnlyDictionary<string, string>(
                new Dictionary<string, string>(step.Arguments, StringComparer.Ordinal)),
            Then = step.Then is null ? step.InstructionId == "if" ? Array.Empty<XyrWorkflowStep>() : null : Array.AsReadOnly(step.Then.Select(Freeze).ToArray()),
            Else = step.Else is null ? step.InstructionId == "if" ? Array.Empty<XyrWorkflowStep>() : null : Array.AsReadOnly(step.Else.Select(Freeze).ToArray())
        };
    }
}