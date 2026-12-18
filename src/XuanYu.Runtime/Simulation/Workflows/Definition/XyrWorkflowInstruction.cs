namespace XuanYu.Runtime;

public enum XyrWorkflowParameterKind
{
    Name,
    Expression
}

public sealed record XyrWorkflowParameter(
    string Id, string DisplayName, XyrWorkflowParameterKind Kind)
{
    public string Help { get; init; } = "";
    public string DefaultValue { get; init; } = Kind == XyrWorkflowParameterKind.Name ? "x" : "0";
    public bool? ExpectedBoolean { get; init; }
    public bool VariableTarget { get; init; }
    public string? MatchingInputName { get; init; }
}

public enum XyrWorkflowEditorKind { Generic, Variable, Condition, Output, Absolute }

public sealed record XyrWorkflowInstruction(
    string Id, string DisplayName, string Category,
    IReadOnlyList<XyrWorkflowParameter> Parameters,
    bool HasBranches,
    Action<XyrWorkflowFrame, XyrWorkflowArguments> Execute)
{
    public XyrWorkflowEditorKind EditorKind { get; init; }
    public bool WritesVariable => Parameters.Any(IsVariableTarget);
    public bool IsVariableTarget(XyrWorkflowParameter parameter) => parameter.VariableTarget ||
        (parameter.Id == "name" && (EditorKind is XyrWorkflowEditorKind.Variable or XyrWorkflowEditorKind.Absolute));
    internal Func<XyrWorkflowArguments, XyrPreparedWorkflowInstruction>? Prepare { get; init; }
    public string Description { get; init; } = "";
    public XyrModelPresentation? ModelInfo { get; init; }
    public IReadOnlyDictionary<string, XuanYu.World.Xys.XysComponent>? XysComponents { get; init; }
    public Func<XyrWorkflowStep, XyrWorkflowCompileContext, System.Linq.Expressions.Expression>? Compile { get; init; }
}

internal sealed record XyrPreparedWorkflowInstruction(
    Action<XyrWorkflowFrame, XyrWorkflowArguments> Execute,
    Func<XyrWorkflowStep, XyrWorkflowCompileContext, System.Linq.Expressions.Expression> Compile);