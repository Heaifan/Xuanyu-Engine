using System.Text.Json;

namespace XuanYu.World.Xys;

public sealed record XysSceneData(Dictionary<string, JsonElement> Schemas,
    Dictionary<Guid, Dictionary<string, Dictionary<string, JsonElement>>> Values)
{
    internal static XysComponent ReadComponent(string id, JsonElement definition)
    {
        var source = JsonSerializer.Serialize(new
        {
            format = "XYS",
            version = XysPackage.Version,
            types = definition.GetProperty("Types").EnumerateObject().Select(p => p.Value).ToArray(),
            properties = definition.GetProperty("Properties"),
            components = new[] { definition.GetProperty("Component") },
            templates = Array.Empty<object>()
        });
        return XysPackage.Parse(source).Components[id];
    }
}