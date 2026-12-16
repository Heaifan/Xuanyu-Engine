using System.Globalization;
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
        { Description = "调用 XYL 模型，将计算结果写入工作流变量。" };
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
}