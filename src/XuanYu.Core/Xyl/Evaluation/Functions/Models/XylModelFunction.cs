namespace XuanYu.Core.Xyl;

internal static class XylModelFunction
{
    internal static void Validate(XylCall call, IXylExecutableModel model)
    {
        if (model.OutputPorts.Count != 1)
            throw new XylException($"模型 {call.Name} 需要恰好一个输出才能直接调用。", call.Position);
        if (call.Arguments.Count > model.Parameters.Count)
            throw new XylException($"模型 {call.Name} 最多接受 {model.Parameters.Count} 个参数。", call.Position);
    }

    internal static XylValue Invoke(XylCall call, IXylExecutableModel model, XylEvaluator evaluator)
    {
        var args = new Dictionary<string, XylValue>(StringComparer.Ordinal);
        for (int i = 0; i < call.Arguments.Count; i++)
            args.Add(model.Parameters[i].Name, evaluator.Evaluate(call.Arguments[i]));
        try { return model.Evaluate(args)[model.OutputPorts[0].Name]; }
        catch (XylModelException error)
        { throw new XylException($"模型 {call.Name}：{error.Message}", call.Position); }
    }
}