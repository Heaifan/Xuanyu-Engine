using System.Collections.ObjectModel;

namespace XuanYu.Core.Xyl;

public sealed partial class XylCompiledCompositeModel
{
    public XylCompositeTraceResult EvaluateTraced(IReadOnlyDictionary<string, XylValue>? overrides = null)
    {
        var traces = new List<XylCompositeStepTrace>(_steps.Length);
        try { return new XylCompositeTraceResult(Execute(overrides, traces), traces, null); }
        catch (XylModelException error) { return new XylCompositeTraceResult(new(), traces, error); }
    }

    private static IReadOnlyDictionary<string, XylValue> TraceStep(CompiledStep step,
        Dictionary<string, XylValue> bindings, List<XylCompositeStepTrace> traces)
    {
        XylModelTraceResult? formula = null;
        XylCompositeTraceResult? composite = null;
        IReadOnlyDictionary<string, XylValue> values = new Dictionary<string, XylValue>();
        XylModelException? error = null;
        try
        {
            switch (step.Model)
            {
                case XylCompiledModel basicModel:
                    formula = basicModel.EvaluateTraced(bindings);
                    values = formula.Values; error = formula.Error;
                    break;
                case XylCompiledCompositeModel compositeModel:
                    composite = compositeModel.EvaluateTraced(bindings);
                    values = composite.Values; error = composite.Error;
                    break;
                default:
                    values = step.Model.Evaluate(bindings);
                    break;
            }
        }
        catch (XylModelException failure) { error = failure; }
        var definition = step.Definition;
        traces.Add(new XylCompositeStepTrace(definition.Id, definition.ModelId, definition.Name,
            new ReadOnlyDictionary<string, XylValue>(bindings),
            new ReadOnlyDictionary<string, XylValue>(new Dictionary<string, XylValue>(values)),
            formula, composite, error));
        if (error is not null) throw error;
        return values;
    }
}