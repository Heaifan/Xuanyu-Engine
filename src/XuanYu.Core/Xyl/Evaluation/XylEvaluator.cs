namespace XuanYu.Core.Xyl;

internal readonly struct XylEvaluator(IReadOnlyDictionary<string, XylValue> variables,
    List<XylTraceEntry>? trace = null, IReadOnlyDictionary<string, IXylExecutableModel>? models = null)
{
    public XylValue Evaluate(XylNode node)
    {
        XylValue value = node switch
        {
            XylLiteral literal => literal.Value,
            XylVariable variable => Resolve(variable),
            XylUnary unary => EvaluateUnary(unary),
            XylBinary binary => EvaluateBinary(binary),
            XylCall call => EvaluateCall(call),
            _ => throw new InvalidOperationException("未知 XYL 语法节点。")
        };
        trace?.Add(new XylTraceEntry(node.Position, Describe(node), value));
        return value;
    }

    private static string Describe(XylNode node) => node switch
    {
        XylLiteral => "literal",
        XylVariable variable => "variable:" + variable.Name,
        XylUnary unary => unary.Operator.ToString(),
        XylBinary binary => binary.Operator.ToString(),
        XylCall call => "call:" + call.Name,
        _ => throw new InvalidOperationException("未知 XYL 语法节点。")
    };

    private XylValue Resolve(XylVariable variable) =>
        variables.TryGetValue(variable.Name, out XylValue value) ? value
            : throw new XylException($"未定义变量：{variable.Name}", variable.Position);

    private XylValue EvaluateUnary(XylUnary node)
    {
        XylValue operand = Evaluate(node.Operand);
        if (node.Operator == XylTokenKind.Not)
            return XylValue.FromBoolean(!operand.RequireBoolean(node.Position));
        double value = operand.RequireNumber(node.Position);
        return XylValue.NumberAt(node.Operator == XylTokenKind.Minus ? -value : value, node.Position);
    }

    private XylValue EvaluateBinary(XylBinary node)
    {
        XylValue left = Evaluate(node.Left);
        int position = node.Position;
        if (node.Operator == XylTokenKind.And)
            return XylValue.FromBoolean(left.RequireBoolean(position) && Evaluate(node.Right).RequireBoolean(position));
        if (node.Operator == XylTokenKind.Or)
            return XylValue.FromBoolean(left.RequireBoolean(position) || Evaluate(node.Right).RequireBoolean(position));
        if (node.Operator is XylTokenKind.Equal or XylTokenKind.NotEqual)
            return EvaluateEquality(node.Operator, left, Evaluate(node.Right), position);
        double a = left.RequireNumber(position);
        double b = Evaluate(node.Right).RequireNumber(position);
        return EvaluateNumbers(node.Operator, a, b, position);
    }

    private static XylValue EvaluateNumbers(XylTokenKind op, double a, double b, int position) => op switch
    {
        XylTokenKind.Greater => XylValue.FromBoolean(a > b),
        XylTokenKind.GreaterEqual => XylValue.FromBoolean(a >= b),
        XylTokenKind.Less => XylValue.FromBoolean(a < b),
        XylTokenKind.LessEqual => XylValue.FromBoolean(a <= b),
        XylTokenKind.Plus => XylValue.NumberAt(a + b, position),
        XylTokenKind.Minus => XylValue.NumberAt(a - b, position),
        XylTokenKind.Multiply => XylValue.NumberAt(a * b, position),
        XylTokenKind.Divide => XylValue.NumberAt(a / NonZero(b, position), position),
        XylTokenKind.Remainder => XylValue.NumberAt(a % NonZero(b, position), position),
        XylTokenKind.Power => XylValue.NumberAt(Math.Pow(a, b), position),
        _ => throw new InvalidOperationException("未知 XYL 二元运算符。")
    };

    private XylValue EvaluateCall(XylCall call)
    {
        if (models is not null && models.TryGetValue(call.Name, out var model))
            return XylModelFunction.Invoke(call, model, this);
        if (call.Name != "if") return XylFunctions.Evaluate(call, this);
        XylFunctions.RequireArity(call, 3);
        bool condition = Evaluate(call.Arguments[0]).RequireBoolean(call.Position);
        return Evaluate(call.Arguments[condition ? 1 : 2]);
    }

    internal static XylValue EvaluateEquality(XylTokenKind op, XylValue left,
        XylValue right, int position)
    {
        if (left.IsBoolean != right.IsBoolean)
            throw new XylException("相等比较要求相同类型。", position);
        bool equal = left.Equals(right);
        return XylValue.FromBoolean(op == XylTokenKind.Equal ? equal : !equal);
    }

    internal static double NonZero(double value, int position) => value == 0
        ? throw new XylException("除数不能为零。", position) : value;
}