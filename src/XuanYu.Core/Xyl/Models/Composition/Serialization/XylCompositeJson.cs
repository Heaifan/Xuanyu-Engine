using System.Text.Json;
using static XuanYu.Core.Xyl.XylModelJson;

namespace XuanYu.Core.Xyl;

public static partial class XylCompositeJson
{
    public const string Version = "0.1.0";

    public static XylCompositeDefinition DeserializeDefinition(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        CheckObject(root, "$", "version", "kind", "name", "description", "parameters", "steps", "outputs");
        if (ReadString(root, "version", "$") != Version)
            throw Invalid("$.version", "不支持的复合模型版本。");
        if (ReadString(root, "kind", "$") != "composite")
            throw Invalid("$.kind", "需要 composite 模型类型。");
        return new XylCompositeDefinition(ReadString(root, "name", "$"),
            ReadArray(root, "parameters", ReadCompositeParameter),
            ReadArray(root, "steps", ReadStep), ReadArray(root, "outputs", ReadOutput),
            ReadString(root, "description", "$", optional: true));
    }

    public static XylCompiledCompositeModel Deserialize(string json,
        Func<Guid, IXylExecutableModel?> resolveModel) =>
        XylCompiledCompositeModel.Compile(DeserializeDefinition(json), resolveModel);

    public static string Serialize(XylCompiledCompositeModel model) => Serialize(model.Definition);

    public static string Serialize(XylCompositeDefinition definition) => WriteCompositeDocument(new
    {
        version = Version,
        kind = "composite",
        name = definition.Name,
        description = definition.Description,
        parameters = definition.Parameters.Select(WriteParameter),
        steps = definition.Steps.Select(s => new
        {
            id = s.Id,
            modelId = s.ModelId,
            name = s.Name,
            bindings = s.Bindings.Select(b => new { parameterName = b.ParameterName, source = WriteSource(b.Source) })
        }),
        outputs = definition.Outputs.Select(o => new
        {
            name = o.Name,
            source = WriteSource(o.Source),
            unit = o.Unit,
            description = o.Description
        })
    });

    private static object WriteSource(XylCompositeSource source) => new { stepId = source.StepId, name = source.Name };
}