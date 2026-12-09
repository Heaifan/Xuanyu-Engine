using System.Globalization;
using System.Net;
using System.Text;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public static partial class XylExperimentReport
{
    public static string Html(XylExperimentAsset asset, string experimentName)
    {
        var records = Records(asset);
        string title = Escape(experimentName);
        var html = new StringBuilder("""
            <!doctype html><html lang="zh-CN"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
            <title>
            """).Append(title).Append("""
            </title><style>
            *{box-sizing:border-box}body{margin:0;background:#f6f8fb;color:#253449;font:14px/1.6 system-ui,sans-serif}main{max-width:1100px;margin:auto;padding:32px}h1{font-size:28px;margin:8px 0}h2{font-size:21px}h3{font-size:16px}section{background:white;border:1px solid #dce3ea;padding:20px;margin:16px 0;border-radius:8px}table{width:100%;border-collapse:collapse}th,td{padding:7px 9px;border-bottom:1px solid #dce3ea;text-align:left;white-space:nowrap}th{background:#edf3f7}pre{white-space:pre-wrap;overflow-wrap:anywhere;background:#f6f8fb;padding:12px}svg{width:100%;height:auto;display:block}small{color:#596b7e}.scroll{overflow:auto}@media print{body{background:white}main{padding:0}section{break-inside:avoid}}
            </style></head><body><main><small>XYLAB / EXPERIMENT REPORT</small><h1>
            """).Append(title).Append("</h1>");
        html.Append($"<p>共 {records.Length} 条运行记录。统计仅基于实际完成的样本，失败样本不纳入有效输出统计。</p>");
        foreach (var record in records) AppendRecord(html, record, asset);
        if (records.Length == 0) html.Append("<section>尚无运行结果。</section>");
        html.Append("<section><h2>当前实验配置</h2><p>此配置可能与历史运行不同。</p><pre>")
            .Append(Escape(XylExperimentConfigurationJson.Serialize(asset.Configuration))).Append("</pre></section>");
        return html.Append("</main></body></html>").ToString();
    }

    private static XylExperimentRecord[] Records(XylExperimentAsset asset)
    {
        var records = new List<XylExperimentRecord>(asset.History ?? []);
        if (asset.Result is { } result)
            records.Add(new(asset.ActiveRecord ?? new(Guid.Empty, "导入的实验结果", null),
                asset.ResultConfiguration ?? asset.Configuration, result));
        return records.ToArray();
    }

    private static void AppendRecord(StringBuilder html, XylExperimentRecord record, XylExperimentAsset asset)
    {
        var info = record.Info; var state = record.Configuration;
        var statistics = XylExperimentStatistics.Calculate(record.Result);
        html.Append("<section><h2>").Append(Escape(info.Name)).Append("</h2><p>")
            .Append(Escape(info.CreatedAt?.ToString("O", CultureInfo.InvariantCulture) ?? "时间未知"))
            .Append($" · {statistics.Completed}/{statistics.PlannedRuns} 次 · 成功 {statistics.Succeeded} · 失败 {statistics.Failed} · 种子 {statistics.Seed}")
            .Append(statistics.Cancelled ? " · 已取消" : " · 已完成").Append(info.Pinned ? " · 已保留" : "").Append("</p>");
        if (ReferenceEquals(record.Result, asset.Result)) html.Append("<p>当前查看记录</p>");
        html.Append("<h3>材料与运行条件</h3><p>")
            .Append($"{state.Objects.Length} 个对象 · {state.Models.Length} 个模型 · 重复 {state.Repetitions} · 预算 {state.MaxRuns}</p>");
        AppendStatistics(html, record, statistics);
        html.Append("<details><summary>完整运行配置、对象属性、公式及依赖快照</summary><pre>")
            .Append(Escape(XylExperimentConfigurationJson.Serialize(state))).Append("</pre></details></section>");
    }

    private static string ObjectName(XylExperimentSessionState state, Guid? id) =>
        state.Objects.FirstOrDefault(o => o.Object.Id == id)?.Object.Name ?? "无对象";
    private static XylExperimentModelEntry Model(XylExperimentSessionState state, Guid id) => state.Models.Single(m => m.InstanceId == id);
    private static string GroupName(XylExperimentSessionState state, XylExperimentGroupStatistics group) =>
        $"#{group.CaseIndex + 1} {ObjectName(state, group.ObjectId)} / {Model(state, group.ModelId).Name}";
    private static string Escape(string value) => WebUtility.HtmlEncode(value);
    private static string Number(double value) => value.ToString("G17", CultureInfo.InvariantCulture);
    private static string Value(XylValue value) => value.IsBoolean ? (value.AsBoolean() ? "true" : "false") : Number(value.AsNumber());
}