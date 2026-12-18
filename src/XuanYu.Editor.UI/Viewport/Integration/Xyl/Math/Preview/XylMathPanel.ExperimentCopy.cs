using XuanYu.Core.Xyl;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private readonly bool _experimentCopy;
    private Action<XylMathModelDefinition>? _applyExperimentCopy;
    internal void OpenExperimentCopy(ProjectResources resources, LeftProjectPanel commands, Guid id,
        XylCompiledMathModel model, Action<XylMathModelDefinition> apply)
    {
        _layoutContext = null;
        _resources = resources; _commands = commands; _applyExperimentCopy = apply;
        Open(id, model);
    }
    internal void ApplyExperimentCopy()
    {
        RequireSource();
        (_applyExperimentCopy ?? throw new InvalidOperationException("没有实验模型副本。"))(_session.Definition);
    }
    internal void StopExperimentCopy()
    {
        _timer.Stop(); _applyExperimentCopy = null;
    }
}