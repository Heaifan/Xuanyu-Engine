namespace XuanYu.Runtime;

public enum XyrWorkflowParameterKind
{
    Name,
    Expression
}

public sealed record XyrWorkflowParameter(
    string Id, string DisplayName, XyrWorkflowParameterKind Kind);

public sealed record XyrWorkflowInstruction(
    string Id, string DisplayName, string Category,
    IReadOnlyList<XyrWorkflowParameter> Parameters,
    bool HasBranches,
    Action<XyrWorkflowFrame, XyrWorkflowArguments> Execute);