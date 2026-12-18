using XuanYu.Runtime;

namespace XuanYu.Editor.Pages;

public sealed partial class Workbench
{
    private readonly List<(string Id, string Name, bool IsEvent)> _runMechanismTracks = [];
    public IReadOnlyList<(string Id, string Name, bool IsEvent)> RunMechanismTracks => _runMechanismTracks;

    private void RegisterTimelineMechanism(string path, Guid id,
        IReadOnlyList<XyrWorkflowStep> steps, XyrWorkflowRegistry registry)
    {
        string key = id.ToString("D");
        Simulation.RegisterRunWorkflow(new XyrMechanismDefinition(key), steps, registry);
        if (!Simulation.IsRunWorkflowRegistered(key)) return;
        _runMechanismTracks.Add((key, Path.GetFileNameWithoutExtension(path), steps[0].InstructionId == XyrEventTrigger.InstructionId));
    }
}