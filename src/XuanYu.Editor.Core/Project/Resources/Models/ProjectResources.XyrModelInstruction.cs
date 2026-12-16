using XuanYu.Core.Xyl;
using XuanYu.Runtime;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public XyrWorkflowInstruction CreateXyrModelInstruction(Guid id)
    {
        var model = LoadXylModel(id);
        string name = model switch
        {
            XylCompiledMathModel math => math.Definition.Name,
            XylCompiledModel legacy => legacy.Definition.Name,
            XylCompiledCompositeModel composite => composite.Definition.Name,
            _ => id.ToString("D")
        };
        return XyrModelInstruction.Create(id, name, model);
    }
}