namespace XuanYu.Core.Xyl;

internal abstract record XylNode(int Position);

internal sealed record XylLiteral(XylValue Value, int Position) : XylNode(Position);
internal sealed record XylVariable(string Name, int Position) : XylNode(Position);
internal sealed record XylUnary(XylTokenKind Operator, XylNode Operand, int Position)
    : XylNode(Position);
internal sealed record XylBinary(XylTokenKind Operator, XylNode Left, XylNode Right, int Position)
    : XylNode(Position);
internal sealed record XylCall(string Name, IReadOnlyList<XylNode> Arguments, int Position)
    : XylNode(Position);