using System.Globalization;
using System.Linq.Expressions;
using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

public static class XyrModelInstruction
{
    public static XyrWorkflowInstruction Create(Guid assetId, string displayName,
        IXylExecutableModel model)
    {
        if (assetId == Guid.Empty) throw new ArgumentException("模型资产 GUID 不能为空。", nameof(assetId));
        var inputs = model.Parameters.ToArray();
        var outputs = model.OutputPorts.ToArray();
        var parameters = inputs.Select(InputParameter).Concat(outputs.Select(OutputParameter)).ToArray();
        return new($"xyl.model:{assetId:D}", displayName, "数学模型", parameters, false,
            (frame, args) => Execute(model, inputs, outputs, frame, args))
        {
            Description = "调用 XYL 模型，将计算结果写入工作流变量。",
            ModelInfo = XyrModelPresentation.Create(assetId, model),
            Compile = (step, context) => Emit(model, inputs, outputs, step, context)
        };
    }

    private static XyrWorkflowParameter InputParameter(XylModelParameter parameter) =>
        new("in." + parameter.Name, parameter.Name, XyrWorkflowParameterKind.Expression)
        {
            DefaultValue = parameter.DefaultValue.IsBoolean
                ? (parameter.DefaultValue.AsBoolean() ? "true" : "false")
                : parameter.DefaultValue.AsNumber().ToString("R", CultureInfo.InvariantCulture),
            ExpectedBoolean = parameter.DefaultValue.IsBoolean,
            MatchingInputName = parameter.Name,
            Help = $"输入参数：{parameter.Description} 单位：{parameter.Unit}"
        };

    private static XyrWorkflowParameter OutputParameter(XylModelPort port) =>
        new("out." + port.Name, port.Name, XyrWorkflowParameterKind.Name)
        {
            DefaultValue = port.Name,
            VariableTarget = true,
            Help = $"输出绑定至工作流变量；类型：{(port.IsBoolean ? "布尔" : "数值")}。{port.Description} 单位：{port.Unit}"
        };

    private static void Execute(IXylExecutableModel model, XylModelParameter[] inputs,
        XylModelPort[] outputs, XyrWorkflowFrame frame, XyrWorkflowArguments args)
    {
        var values = new Dictionary<string, XylValue>(inputs.Length, StringComparer.Ordinal);
        foreach (var input in inputs)
            values.Add(input.Name, args.Evaluate("in." + input.Name, frame));
        var result = model.Evaluate(values);
        foreach (var output in outputs)
            frame.SetVariable(args.Name("out." + output.Name), result[output.Name]);
    }

    private static Expression Emit(IXylExecutableModel model, XylModelParameter[] inputs,
        XylModelPort[] outputs, XyrWorkflowStep step, XyrWorkflowCompileContext context)
    {
        var dictionary = typeof(Dictionary<string, XylValue>);
        var values = Expression.ListInit(Expression.New(dictionary.GetConstructor([typeof(int)])!,
            Expression.Constant(inputs.Length)), inputs.Select(input => Expression.ElementInit(
            dictionary.GetMethod(nameof(Dictionary<string, XylValue>.Add))!, Expression.Constant(input.Name),
            context.Evaluate(step.Arguments["in." + input.Name]))));
        var result = Expression.Variable(typeof(IReadOnlyDictionary<string, XylValue>), "modelResult");
        // 所有输入均在模型调用时求值，模型只执行一次，随后才按端口顺序写回变量。
        var body = new List<Expression> { Expression.Assign(result,
            Expression.Call(Expression.Constant(model, typeof(IXylExecutableModel)),
                nameof(IXylExecutableModel.Evaluate), null, values)) };
        foreach (var output in outputs)
            body.Add(context.SetVariable(step.Arguments["out." + output.Name],
                Expression.Property(result, "Item", Expression.Constant(output.Name))));
        body.Add(Expression.Empty());
        return Expression.Block([result], body);
    }
}