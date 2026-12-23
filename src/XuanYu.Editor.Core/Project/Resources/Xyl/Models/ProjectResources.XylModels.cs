using System.Text;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public const string XylModelExtension = ".xymdl";
    public const string XylCompositeModelExtension = ".xycmp";

    public IReadOnlyList<string> XylModelFiles() => ProjectCatalog.Read(Project).Descendants()
        .Where(n => ProjectResourceTypes.IsXylModel(n.Kind)).Select(n => n.Path).ToArray();

    public string CreateXylModel(string name, XylModelDefinition definition, string? parent = null) => CreateModelFile(name,
        XylModelExtension, XylModelJson.Serialize(XylCompiledModel.Compile(definition)), parent: parent);

    public string CreateXylCompositeModel(string name, XylCompositeDefinition definition, string? parent = null)
    {
        var loader = new XylAssetLoader(this);
        var model = loader.CompileComposite(definition);
        return CreateModelFile(name, XylCompositeModelExtension, XylCompositeJson.Serialize(model), parent: parent);
    }

    public (Guid AssetId, IXylExecutableModel Model) OpenXylModel(string path)
    {
        string file = ResourcePath(path);
        if (!ProjectResourceTypes.IsXylModel(ProjectResourceTypes.Classify(Path.GetFileName(file), false)))
            throw new ArgumentException("请选择 XYL 模型资产。", nameof(path));
        Guid id = Register(file);
        return (id, LoadXylModel(id));
    }

    public IXylExecutableModel LoadXylModel(Guid id) => new XylAssetLoader(this).Load(id)
        ?? throw new XylModelException($"模型资产不存在：{id:D}");

    public string UpdateXylModel(Guid id, XylModelDefinition definition)
    {
        string file = RequireModelPath(InspectReferences(), id, ProjectResourceKind.XylModel);
        string source = XylModelJson.Serialize(XylCompiledModel.Compile(definition));
        WriteXylSource(file, source);
        return file;
    }

    public string UpdateXylCompositeModel(Guid id, XylCompositeDefinition definition)
    {
        var loader = new XylAssetLoader(this);
        string file = RequireModelPath(loader.Report, id, ProjectResourceKind.XylCompositeModel);
        var model = loader.CompileComposite(definition, id);
        WriteXylSource(file, XylCompositeJson.Serialize(model));
        return file;
    }

    private string CreateModelFile(string name, string extension, string source, bool syncMathName = false, string? parent = null)
    {
        name = ProjectFileFormats.CanonicalName(name.Trim());
        if (name.Length == 0 || name.Equals(extension, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("请输入模型资产文件名。", nameof(name));
        if (!name.EndsWith(extension, StringComparison.OrdinalIgnoreCase)) name += extension;
        string folder = parent ?? EnsureStarterFolder(EnsureBoundStarterFolder("Lab", FolderSystem.Xyl), "Models");
        string target = Destination(folder, name);
        RequireVacant(target);
        if (syncMathName) source = XylRenamedMathSource(source, target) ?? source;
        WriteFile(target, output => output.Write(Encoding.UTF8.GetBytes(source)), true);
        return target;
    }

    private string RequireModelPath(ProjectReferenceReport report, Guid id, ProjectResourceKind kind)
    {
        string path = report.Find(id) ?? throw new InvalidOperationException($"模型资产已删除或不在当前项目：{id:D}");
        if (ProjectResourceTypes.Classify(Path.GetFileName(path), false) != kind)
            throw new InvalidOperationException("模型类型不匹配，请另存为对应类型的资产。");
        return ResourcePath(path);
    }
}