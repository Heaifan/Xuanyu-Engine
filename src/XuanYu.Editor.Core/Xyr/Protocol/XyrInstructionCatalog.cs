using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using XuanYu.Runtime;

namespace XuanYu.Editor.Xyr;

public static class XyrInstructionCatalog
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.Create(System.Text.Unicode.UnicodeRanges.All),
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Describe(XyrWorkflowRegistry registry)
    {
        var instructions = registry.Instructions.Select(i => new
        {
            i.Id, i.DisplayName, i.Category, i.Description, i.HasBranches, i.WritesVariable,
            parameters = i.Parameters.Select(p => new
            {
                p.Id, p.DisplayName, p.Kind, p.Help, p.DefaultValue,
                variableTarget = i.IsVariableTarget(p), p.MatchingInputName,
                expectedType = p.Kind == XyrWorkflowParameterKind.Name ? "identifier" :
                    p.ExpectedBoolean switch { true => "boolean", false => "number", null => "number|boolean" }
            })
        });
        return JsonSerializer.Serialize(new
        {
            version = 1,
            rules = "每步使用唯一非空 GUID 作为 id。instructionId 取指令 id。arguments 必须包含全部参数，值均为字符串。仅分支指令允许 then 和 else 步骤数组。",
            instructions
        }, Options);
    }
}