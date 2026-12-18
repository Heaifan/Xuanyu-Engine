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
        string source = XyrWorkflowJson.Serialize(steps, CreateXyrRegistryForWorkflow(steps));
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
        var steps = XyrWorkflowJson.ReadDraft(File.ReadAllText(file));
        XyrWorkflowCompiler.Compile(steps, CreateXyrRegistryForWorkflow(steps));
        return (Register(file), steps);
    }

    public string UpdateXyrWorkflow(Guid id, IReadOnlyList<XyrWorkflowStep> steps)
    {
        string file = InspectReferences().Find(id)
            ?? throw new InvalidOperationException("机制资产已删除或身份不唯一，请另存。");
        if (ProjectResourceTypes.Classify(Path.GetFileName(file), false) != ProjectResourceKind.XyrWorkflow)
            throw new InvalidOperationException("机制资产类型已改变，请另存。");
        WriteXylSource(ResourcePath(file), XyrWorkflowJson.Serialize(steps, CreateXyrRegistryForWorkflow(steps)));
        return file;
    }

    // 资产读写只加载实际引用的模型，避免无关损坏模型阻断已有机制。
    private XyrWorkflowRegistry CreateXyrRegistryForWorkflow(IReadOnlyList<XyrWorkflowStep> steps)
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        foreach (Guid id in ReferencedXyrModels(steps).Distinct())
            registry.Register(CreateXyrModelInstruction(id));
        if (XyrXysFieldInstructions.UsesFields(steps)) RegisterXyrXysFields(registry, null, true);
        return registry;
    }

    internal static IEnumerable<Guid> ReferencedXyrModels(IReadOnlyList<XyrWorkflowStep> steps)
    {
        const string prefix = "xyl.model:";
        foreach (var step in steps)
        {
            if (step.InstructionId.StartsWith(prefix, StringComparison.Ordinal) &&
                Guid.TryParseExact(step.InstructionId[prefix.Length..], "D", out Guid id))
                yield return id;
            foreach (Guid nested in ReferencedXyrModels(step.Then ?? [])) yield return nested;
            foreach (Guid nested in ReferencedXyrModels(step.Else ?? [])) yield return nested;
        }
    }
}