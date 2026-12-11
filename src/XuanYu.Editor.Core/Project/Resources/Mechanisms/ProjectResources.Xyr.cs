using System.Text;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public const string XyrWorkflowExtension = ".xyrwf";

    public string CreateXyrWorkflow(string name, IReadOnlyList<XyrWorkflowStep> steps)
    {
        name = ProjectFileFormats.CanonicalName(name.Trim());
        if (!name.EndsWith(XyrWorkflowExtension, StringComparison.OrdinalIgnoreCase))
            name += XyrWorkflowExtension;
        if (name.Equals(XyrWorkflowExtension, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("请输入机制资产名称。");
        string source = XyrWorkflowJson.Serialize(steps);
        string simulation = EnsureStarterFolder(Project.RootPath, "Simulation");
        string folder = EnsureStarterFolder(simulation, "Mechanisms");
        string target = Destination(folder, name);
        RequireVacant(target);
        WriteFile(target, output => output.Write(Encoding.UTF8.GetBytes(source)), true);
        return target;
    }

    public (Guid AssetId, IReadOnlyList<XyrWorkflowStep> Steps) OpenXyrWorkflow(string path)
    {
        string file = ResourcePath(path);
        if (ProjectResourceTypes.Classify(Path.GetFileName(file), false) != ProjectResourceKind.XyrWorkflow)
            throw new ArgumentException("请选择 XYR 机制资产。");
        var steps = XyrWorkflowJson.Deserialize(File.ReadAllText(file));
        return (Register(file), steps);
    }

    public string UpdateXyrWorkflow(Guid id, IReadOnlyList<XyrWorkflowStep> steps)
    {
        string file = InspectReferences().Find(id)
            ?? throw new InvalidOperationException("机制资产已删除或身份不唯一，请另存。");
        if (ProjectResourceTypes.Classify(Path.GetFileName(file), false) != ProjectResourceKind.XyrWorkflow)
            throw new InvalidOperationException("机制资产类型已改变，请另存。");
        WriteXylSource(ResourcePath(file), XyrWorkflowJson.Serialize(steps));
        return file;
    }
}