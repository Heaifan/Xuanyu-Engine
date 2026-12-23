using System.Text.Json;
using System.Xml;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    private static readonly StringComparer ResourcePathComparer = OperatingSystem.IsWindows()
        ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    public ProjectReferenceReport ReferenceReport { get; private set; } = ProjectReferenceReport.Empty;
    public ProjectReferenceReport InspectReferences() => BuildReferenceReport(ProjectCatalog.Read(Project));
    public (ProjectFileNode Root, ProjectReferenceReport References) InspectResourceCatalog()
    {
        var root = ProjectCatalog.Read(Project);
        return (root, BuildReferenceReport(root));
    }

    private ProjectReferenceReport BuildReferenceReport(ProjectFileNode root)
    {
        var nodes = root.Descendants().Where(n => ProjectResourceTypes.CanRegister(n.Kind)).ToArray();
        var byPath = nodes.ToDictionary(n => n.Path, ResourcePathComparer);
        var identities = new Dictionary<Guid, List<string>>();
        var issues = new List<ProjectReferenceIssue>(); var links = new List<ProjectReference>();
        var sources = new List<ProjectReference>();
        foreach (var node in nodes)
        {
            try
            {
                var id = ReadRegistered(node.Path) ?? throw new InvalidDataException("资源未登记。");
                if (!identities.TryGetValue(id, out var paths)) identities.Add(id, paths = []);
                paths.Add(node.Path);
            }
            catch (Exception error) when (ReferenceReadError(error))
            { issues.Add(new(ProjectReferenceIssueKind.Identity, node.Path, error.Message)); }
            try
            {
                if (node.Kind == ProjectResourceKind.XylExperiment)
                    sources.AddRange(ProjectReferenceReader.ReadExperimentSources(node.Path));
                else links.AddRange(ProjectReferenceReader.Read(node));
            }
            catch (Exception error) when (ReferenceReadError(error))
            { issues.Add(new(ProjectReferenceIssueKind.Read, node.Path, error.Message)); }
        }
        foreach (var pair in identities.Where(p => p.Value.Count > 1))
            foreach (string path in pair.Value)
                issues.Add(new(ProjectReferenceIssueKind.Identity, path, $"重复 GUID：{pair.Key:D}"));
        var resolved = links.Select(link => ResolveReference(link, identities, byPath, issues)).ToArray();
        var provenance = sources.Select(link => ResolveReference(link, identities, byPath, issues, true)).ToArray();
        var used = resolved.Where(r => r.TargetPath is not null).Select(r => r.TargetPath!).ToHashSet(ResourcePathComparer);
        var unused = identities.Where(p => p.Value.Count == 1).Select(p => p.Value[0]).Where(p => !used.Contains(p)).ToArray();
        return new(resolved, issues.AsReadOnly(), unused, identities.ToDictionary(p => p.Key,
            p => (IReadOnlyList<string>)p.Value.AsReadOnly())) { ExperimentSources = provenance };
    }

    private ProjectReference ResolveReference(ProjectReference link, Dictionary<Guid, List<string>> identities,
        Dictionary<string, ProjectFileNode> nodes, List<ProjectReferenceIssue> issues, bool sourceOnly = false)
    {
        string? path = link.TargetPath;
        if (link.TargetId is Guid id)
        {
            if (!identities.TryGetValue(id, out var paths))
                return sourceOnly ? link : Issue(ProjectReferenceIssueKind.Missing, $"缺少引用资源 GUID：{id:D}");
            if (paths.Count != 1)
                return Issue(ProjectReferenceIssueKind.Ambiguous, $"引用 GUID 不唯一：{id:D}");
            path = paths[0];
        }
        if (path is null || !nodes.TryGetValue(path, out var target))
            return Issue(path is not null && !Inside(Project.RootPath, path) ? ProjectReferenceIssueKind.External :
                ProjectReferenceIssueKind.Missing, $"项目内无法解析 SVG 路径：{path}");
        link = link with { TargetPath = target.Path };
        var sourceKind = nodes[link.SourcePath].Kind;
        bool model = ProjectResourceTypes.IsXylModel(sourceKind) || sourceKind == ProjectResourceKind.XyrWorkflow;
        bool valid = link.ExpectedKind switch
        {
            ProjectResourceKind.XysAsset => target.Kind == ProjectResourceKind.XysAsset &&
                ProjectAssetClassification.Classify(target) == ProjectAssetKind.XysTemplate,
            ProjectResourceKind.XylObject => target.Kind == ProjectResourceKind.XylObject,
            ProjectResourceKind.XylModel => ProjectResourceTypes.IsXylModel(target.Kind),
            _ => model ? ProjectResourceTypes.IsXylModel(target.Kind) : target.Kind == ProjectResourceKind.Vector
        };
        return valid ? link : Issue(ProjectReferenceIssueKind.WrongType,
            link.ExpectedKind is null ? $"引用目标不是 {(model ? "XYL 模型" : "SVG")}：{target.Path}" :
                $"引用目标资产类型不正确：{target.Path}");

        ProjectReference Issue(ProjectReferenceIssueKind kind, string message)
        { issues.Add(new(kind, link.SourcePath, message)); return link; }
    }

    private static bool ReferenceReadError(Exception error) => error is IOException or InvalidDataException or
        UnauthorizedAccessException or JsonException or XmlException or FormatException or ArgumentException or
        InvalidOperationException or KeyNotFoundException or OverflowException;
}