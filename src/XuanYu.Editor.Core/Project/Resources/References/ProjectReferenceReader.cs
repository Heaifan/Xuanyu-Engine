using System.Text.Json;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyr;
using XuanYu.Editor.Xyv;
using XuanYu.World.Xys;

namespace XuanYu.Editor.Xya;

internal static partial class ProjectReferenceReader
{
    public static ProjectReference[] Read(ProjectFileNode node) => node.Kind switch
    {
        ProjectResourceKind.Vector => XyvDocument.ReadReferences(XyvDocument.ReadAssetRoot(node.Path))
            .Select(id => ById(node.Path, id)).ToArray(),
        ProjectResourceKind.Json => ReadXys(node.Path),
        ProjectResourceKind.Scene => ReadScene(node.Path),
        ProjectResourceKind.XylObject => ReadXylObject(node.Path),
        ProjectResourceKind.XylModel => ReadMath(node.Path),
        ProjectResourceKind.XylCompositeModel => XylCompositeJson.DeserializeDefinition(File.ReadAllText(node.Path))
            .Steps.Where(step => step.InlineFormula is null).Select(step => ById(node.Path, step.ModelId)).Distinct().ToArray(),
        ProjectResourceKind.XyrWorkflow => ReadWorkflow(node.Path),
        _ => []
    };

    private static ProjectReference[] ReadWorkflow(string path) => ProjectResources
        .ReferencedXyrModels(XyrWorkflowJson.ReadDraft(File.ReadAllText(path)))
        .Distinct().Select(id => ById(path, id)).ToArray();

    private static ProjectReference[] ReadXylObject(string path) =>
        XylExperimentJson.DeserializeObject(File.ReadAllText(path)).XysTemplateId is Guid id
            ? [ById(path, id) with { ExpectedKind = ProjectResourceKind.XysAsset }] : [];

    private static ProjectReference[] ReadMath(string path)
    {
        var definition = XylMathModelJson.ReadIfUnified(File.ReadAllText(path));
        return definition is null ? [] : definition.References.Values.Distinct().Select(id => ById(path, id)).ToArray();
    }

    private static ProjectReference ById(string path, Guid id) => id != Guid.Empty
        ? new(path, id, null, false) : throw new InvalidDataException("引用 GUID 为空。");

    private static ProjectReference[] ReadXys(string path)
    {
        string source = File.ReadAllText(path);
        using var document = JsonDocument.Parse(source);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("format", out var format) ||
            format.ValueKind != JsonValueKind.String || format.GetString() != "XYS") return [];
        return XysPackage.Parse(source).Templates.Values.Where(t => t.Representation is not null)
            .Select(t => ById(path, t.Representation!.Asset)).Distinct().ToArray();
    }

    private static ProjectReference[] ReadScene(string path)
    {
        using var file = File.OpenRead(path);
        using var document = JsonDocument.Parse(file);
        var root = document.RootElement;
        if (root.GetProperty("Version").GetInt32() is not (1 or 2 or 3 or 4 or 5))
            throw new InvalidDataException("不支持的场景版本，无法检查资源引用。");
        var links = new List<ProjectReference>();
        foreach (var part in root.GetProperty("Entities").EnumerateArray())
        {
            if (!part.TryGetProperty("Representation", out var data) || data.ValueKind == JsonValueKind.Null) continue;
            if (data.TryGetProperty("AssetGuid", out var id) && id.ValueKind != JsonValueKind.Null)
                links.Add(ById(path, id.GetGuid()));
            else if (data.TryGetProperty("SvgPath", out var asset) && asset.ValueKind != JsonValueKind.Null)
            {
                string value = asset.GetString() ?? throw new InvalidDataException("SVG 路径无效。");
                if (string.IsNullOrWhiteSpace(value)) throw new InvalidDataException("SVG 路径为空。");
                links.Add(new(path, null, Path.GetFullPath(value, Path.GetDirectoryName(path)!), true));
            }
        }
        return links.Distinct().ToArray();
    }
}