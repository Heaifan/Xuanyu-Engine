using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public XylCompiledMathModel CompileXylMathModel(XylMathModelDefinition definition, Guid? id = null) =>
        new XylAssetLoader(this).CompileMath(definition, id);

    public string CreateXylMathModel(string name, XylMathModelDefinition definition, string? parent = null)
    {
        var model = CompileXylMathModel(definition);
        return CreateModelFile(name, XylModelExtension, XylMathModelJson.Serialize(model.Definition), syncMathName: true, parent: parent);
    }

    public string UpdateXylMathModel(Guid id, XylMathModelDefinition definition)
    {
        var loader = new XylAssetLoader(this);
        string path = RequireModelPath(loader.Report, id, ProjectResourceKind.XylModel);
        var model = loader.CompileMath(definition with { Name = Path.GetFileNameWithoutExtension(path) }, id);
        WriteXylSource(path, XylMathModelJson.Serialize(model.Definition));
        return path;
    }
}