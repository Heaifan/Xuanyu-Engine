using XuanYu.Core.Xyl;
using XuanYu.Runtime;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public XyrWorkflowRegistry CreateXyrWorkflowRegistry() => CreateXyrWorkflowRegistry(null);

    public XyrWorkflowRegistry CreateXyrWorkflowRegistry(Action<string>? reportError)
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        foreach (string path in XylModelFiles().OrderBy(path => path, StringComparer.Ordinal))
        {
            try
            {
                var (id, model) = OpenXylModel(path);
                registry.Register(CreateXyrModelInstruction(id, model, path));
            }
            catch (Exception error) when (reportError is not null &&
                (ReferenceReadError(error) || error is XylException || error is XylModelException))
            {
                reportError($"数学模型积木未注册：{path}：{error.Message}");
            }
        }
        RegisterXyrXysFields(registry, reportError, false);
        return registry;
    }

    public XyrWorkflowInstruction CreateXyrModelInstruction(Guid id)
    {
        var loader = new XylAssetLoader(this);
        var model = loader.Load(id) ?? throw new XylModelException($"模型资产不存在：{id:D}");
        return CreateXyrModelInstruction(id, model, loader.Report.Find(id)!);
    }

    private XyrWorkflowInstruction CreateXyrModelInstruction(Guid id, IXylExecutableModel model, string path)
    {
        string name = model switch
        {
            XylCompiledMathModel math => math.Definition.Name,
            XylCompiledModel legacy => legacy.Definition.Name,
            XylCompiledCompositeModel composite => composite.Definition.Name,
            _ => id.ToString("D")
        };
        var instruction = XyrModelInstruction.Create(id, name, model);
        return instruction with { ModelInfo = instruction.ModelInfo! with
            { AssetPath = Path.GetRelativePath(Project.RootPath, path) } };
    }
}