using System.Collections.ObjectModel;
using System.Text.Json;
using XuanYu.World.Ecs;

namespace XuanYu.World.Xys;

public sealed class XysPackage
{
    private readonly JsonElement _source;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.Create(System.Text.Unicode.UnicodeRanges.All)
    };
    public JsonElement Source => _source;
    public IReadOnlyDictionary<string, XysType> Types { get; }
    public IReadOnlyDictionary<string, XysField> Properties { get; }
    public IReadOnlyDictionary<string, XysComponent> Components { get; }
    public IReadOnlyDictionary<string, XysTemplate> Templates { get; }

    public const string Version = "0.2.0";
    private XysPackage(JsonElement source)
    {
        _source = source;
        if (source.ValueKind != JsonValueKind.Object ||
            !source.TryGetProperty("version", out var version) || version.ValueKind != JsonValueKind.String ||
            version.GetString() != Version)
            throw new InvalidDataException("XYS 仅支持 0.2.0 协议，请使用新版资源包。");
        const string keys = "format version types properties components templates";
        XysJson.Shape(source, keys, keys);
        if (XysJson.Text(source.GetProperty("format")) != "XYS")
            throw new InvalidDataException("无效的 XYS 资源包。");
        var resolver = new XysTypeResolver(source.GetProperty("types"));
        Types = new ReadOnlyDictionary<string, XysType>(resolver.Types.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal));
        Properties = new ReadOnlyDictionary<string, XysField>(XysJson.Array(source.GetProperty("properties"))
            .Select(v => XysField.Read(v, resolver, "property.")).ToDictionary(p => p.Id, StringComparer.Ordinal));
        Components = new ReadOnlyDictionary<string, XysComponent>(XysJson.Array(source.GetProperty("components"))
            .Select(v => XysComponent.Read(v, Properties)).ToDictionary(v => v.Schema.Id, StringComparer.Ordinal));
        XysSchemaDefinition.Attach(source, Components);
        var templates = XysJson.Array(source.GetProperty("templates"))
            .Select(v => XysTemplate.Read(v, Components)).ToDictionary(v => v.Id, StringComparer.Ordinal);
        XysCompositionGraph.Compile(source, templates, Components);
        Templates = new ReadOnlyDictionary<string, XysTemplate>(templates);
    }

    public static XysPackage Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return new XysPackage(document.RootElement.Clone());
        }
        catch (Exception e) when (e is JsonException or ArgumentException or InvalidOperationException or
            FormatException or OverflowException or KeyNotFoundException)
        {
            throw new InvalidDataException($"XYS 数据无效：{e.Message}", e);
        }
    }

    public string ToJson() => JsonSerializer.Serialize(_source, JsonOptions);
    public static XysPackage Load(string path) => Parse(File.ReadAllText(path));
    public void Save(string path) => File.WriteAllText(path, ToJson());

    public void Register(EcsWorld world)
    {
        foreach (var component in Components.Values) world.RegisterDynamic(component.Schema);
    }

    public EntityId InstantiateBase(EcsWorld world, string template)
    {
        var definition = Templates[template];
        if (definition.HasComposition) throw new InvalidOperationException("复合模板请使用 Instantiate。");
        foreach (var component in definition.Components)
            if (!XysSchemaDefinition.Matches(world.GetDynamicSchema(component.Component.Schema.Id), component.Component.Schema))
                throw new InvalidOperationException("模板与世界注册的组件定义不一致。");
        EntityId entity = world.Create();
        foreach (var component in definition.Components) component.Attach(world, entity);
        return entity;
    }

    public XysInstantiation Instantiate(EcsWorld world, string template) =>
        XysInstantiator.Create(this, world, Templates[template]);
}