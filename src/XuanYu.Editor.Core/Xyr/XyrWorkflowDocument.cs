using XuanYu.Runtime;

namespace XuanYu.Editor.Xyr;

public sealed class XyrWorkflowDocument
{
    public XyrWorkflowDraft Draft { get; } = new();
    public HashSet<Guid> Breakpoints { get; } = [];
    public Guid? AssetId { get; private set; }
    public string? Path { get; set; }
    public string? PendingSource { get; set; }
    private IReadOnlyList<XyrWorkflowStep> _savedSteps;
    public bool IsDirty => !ReferenceEquals(_savedSteps, Draft.Steps) || PendingSource is not null;
    public XyrWorkflowDocument(Guid? id = null, string? path = null, IReadOnlyList<XyrWorkflowStep>? steps = null)
    {
        AssetId = id; Path = path;
        Draft.Load(steps ?? Array.Empty<XyrWorkflowStep>()); _savedSteps = Draft.Steps;
    }
    public void MarkSaved(Guid id, string path)
    { AssetId = id; Path = path; _savedSteps = Draft.Steps; }
}