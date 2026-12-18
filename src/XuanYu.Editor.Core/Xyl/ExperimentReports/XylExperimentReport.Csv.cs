using System.Text;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public static partial class XylExperimentReport
{
    public static string Csv(XylExperimentAsset asset)
    {
        var records = Records(asset);
        var inputs = records.SelectMany(r => r.Configuration.Models).SelectMany(m => m.Model.Parameters)
            .Select(p => p.Name).Distinct(StringComparer.Ordinal).ToArray();
        var outputs = records.SelectMany(r => r.Configuration.Models).SelectMany(m => m.Model.OutputPorts)
            .Select(p => p.Name).Distinct(StringComparer.Ordinal).ToArray();
        var csv = new StringBuilder();
        CsvRow(csv, ["record_id", "record_name", "created_at", "seed", "case", "object_id", "object", "model_id", "model", "combination", "repeat",
            .. inputs.Select(p => "input:" + p), .. outputs.Select(p => "output:" + p), "status", "error"]);
        foreach (var record in records)
            foreach (var sample in record.Result.Samples)
                CsvRow(csv, [record.Info.Id == Guid.Empty ? "" : record.Info.Id.ToString("D"), TextCell(record.Info.Name),
                    record.Info.CreatedAt?.ToString("O", System.Globalization.CultureInfo.InvariantCulture) ?? "", record.Result.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    (sample.CaseIndex + 1).ToString(), sample.ObjectId?.ToString("D") ?? "", TextCell(ObjectName(record.Configuration, sample.ObjectId)),
                    sample.ModelId.ToString("D"), TextCell(Model(record.Configuration, sample.ModelId).Name), (sample.CombinationIndex + 1).ToString(),
                    (sample.RepeatIndex + 1).ToString(), .. inputs.Select(p => Cell(sample.Inputs, p)), .. outputs.Select(p => Cell(sample.Outputs, p)),
                    sample.Succeeded ? "success" : "failure", TextCell(sample.Error ?? "")]);
        return csv.ToString();
    }

    private static string Cell(IReadOnlyDictionary<string, XylValue>? values, string name) =>
        values is not null && values.TryGetValue(name, out var value) ? Value(value) : "";

    // 外部名称可能以电子表格公式字符开头；只保护文本字段，不改变数值样本。
    private static string TextCell(string text) => text.TrimStart().StartsWith('=') || text.TrimStart().StartsWith('+') ||
        text.TrimStart().StartsWith('-') || text.TrimStart().StartsWith('@') ? "'" + text : text;

    private static void CsvRow(StringBuilder csv, string[] cells) => csv.AppendJoin(',', cells.Select(value =>
        "\"" + value.Replace("\"", "\"\"") + "\"")).Append("\r\n");
}