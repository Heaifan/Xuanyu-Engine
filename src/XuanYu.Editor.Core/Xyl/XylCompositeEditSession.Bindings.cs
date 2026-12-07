using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.Xyl;

public sealed partial class XylCompositeEditSession
{
    public Guid AddStep(ProjectResources resources, Guid modelId, string name)
    {
        var id = Guid.NewGuid();
        Apply(resources, Definition with { Steps = [..Definition.Steps, new(id, modelId, name, [])] });
        return id;
    }
    public void SetBinding(ProjectResources resources, Guid stepId, string parameter, XylCompositeSource? source)
    {
        var step = Definition.Steps.Single(s => s.Id == stepId);
        var bindings = step.Bindings.Where(b => b.ParameterName != parameter).ToList();
        if (source is not null) bindings.Add(new(parameter, source));
        var replacement = step with { Bindings = bindings.ToArray() };
        Apply(resources, Definition with { Steps = Definition.Steps.Select(s => s.Id == stepId ? replacement : s).ToArray() });
    }
    public void RemoveStep(ProjectResources resources, Guid stepId) => Apply(resources,
        Definition with { Steps = Definition.Steps.Where(s => s.Id != stepId).ToArray() });
    public void SetOutput(ProjectResources resources, XylCompositeOutput output)
    {
        var outputs = Definition.Outputs.ToList(); int index = outputs.FindIndex(o => o.Name == output.Name);
        if (index < 0) outputs.Add(output); else outputs[index] = output;
        Apply(resources, Definition with { Outputs = outputs.ToArray() });
    }
    public void RemoveOutput(ProjectResources resources, string name) => Apply(resources,
        Definition with { Outputs = Definition.Outputs.Where(o => o.Name != name).ToArray() });
}