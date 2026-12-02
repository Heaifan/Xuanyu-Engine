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
    public IReadOnlyDictionary<string, XysComponent> Components { get; }
    public IReadOnlyDictionary<string, XysTemplate> Templates { get; }

    private XysPackage(JsonElement source)
    {
        _source = source;
        XysJson.Shape(source, "format version types components relationTypes templates",
            "format version types components relationTypes templates");
        if (XysJson.Text(source.GetProperty("format")) != "XYS" || XysJson.Text(source.GetProperty("version")) != "0.1.0")
            throw new InvalidDataException("不支持的 XYS 协议版本。");
        var resolver = new XysTypeResolver(source.GetProperty("types"));
        Types = new ReadOnlyDictionary<string, XysType>(resolver.Types.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal));
        Components = new ReadOnlyDictionary<string, XysComponent>(XysJson.Array(source.GetProperty("components"))
            .Select(v => XysComponent.Read(v, resolver)).ToDictionary(v => v.Schema.Id, StringComparer.Ordinal));
        var templates = XysJson.Array(source.GetProperty("templates"))
            .Select(v => XysTemplate.Read(v, Components)).ToDictionary(v => v.Id, StringComparer.Ordinal);
        XysCompositionGraph.Compile(source, templates, Components);
        Templates = new ReadOnlyDictionary<string, XysTemplate>(templates);
        // 关系路径解析和引用绑定留待 XYS-03。
        XysCompositionShape.Validate(source, Components);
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
            if (!ReferenceEquals(world.GetDynamicSchema(component.Component.Schema.Id), component.Component.Schema))
                throw new InvalidOperationException("模板与世界注册的组件定义不一致。");
        EntityId entity = world.Create();
        foreach (var component in definition.Components) component.Attach(world, entity);
        return entity;
    }

    public XysInstantiation Instantiate(EcsWorld world, string template) =>
        XysInstantiator.Create(this, world, Templates[template]);
}