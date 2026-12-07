using static XuanYu.Core.Xyl.XylModelJson;

namespace XuanYu.Core.Xyl;

public static partial class XylMathModelJson
{
    public static string Serialize(XylMathModelDefinition definition)
    {
        var document = new Dictionary<string, object>
        {
            ["name"] = definition.Name,
            ["inputs"] = definition.Inputs.ToDictionary(p => p.Name, WriteInput, StringComparer.Ordinal),
            ["formulas"] = definition.Formulas.ToDictionary(f => f.Name, WriteFormula, StringComparer.Ordinal),
            ["outputs"] = definition.Outputs
        };
        if (definition.Description.Length > 0) document.Add("description", definition.Description);
        if (definition.References.Count > 0) document.Add("references", definition.References);
        return WriteCompositeDocument(document);
    }

    private static object WriteInput(XylModelParameter input)
    {
        object value = input.DefaultValue.IsBoolean ? (object)input.DefaultValue.AsBoolean() :
            input.DefaultValue.AsNumber();
        if (input.Unit.Length == 0 && input.Description.Length == 0) return value;
        var fields = new Dictionary<string, object> { ["value"] = value };
        WriteMetadata(fields, input.Unit, input.Description);
        return fields;
    }

    private static object WriteFormula(XylModelOutput formula)
    {
        if (!formula.IsBoolean && formula.Unit.Length == 0 && formula.Description.Length == 0)
            return formula.Expression;
        var fields = new Dictionary<string, object> { ["expression"] = formula.Expression };
        if (formula.IsBoolean) fields.Add("type", "boolean");
        WriteMetadata(fields, formula.Unit, formula.Description);
        return fields;
    }

    private static void WriteMetadata(Dictionary<string, object> fields, string unit, string description)
    {
        if (unit.Length > 0) fields.Add("unit", unit);
        if (description.Length > 0) fields.Add("description", description);
    }
}