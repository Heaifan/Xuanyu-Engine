using System.Text;
using System.Xml.Linq;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public static partial class XylExperimentReport
{
    private static void AppendStatistics(StringBuilder html, XylExperimentRecord record, XylExperimentStatisticsResult report)
    {
        html.Append("<h3>实验组完成情况</h3><div class=\"scroll\"><table><thead><tr><th>实验组</th><th>完成</th><th>成功</th><th>失败</th></tr></thead><tbody>");
        foreach (var group in report.Groups)
            Row(html, GroupName(record.Configuration, group), group.Completed.ToString(), group.Succeeded.ToString(), group.Failed.ToString());
        html.Append("</tbody></table></div>");
        html.Append("<h3>数值统计（总体标准差）</h3><div class=\"scroll\"><table><thead><tr><th>实验组</th><th>输出</th><th>有效</th><th>最小</th><th>最大</th><th>均值</th><th>中位数</th><th>Q1</th><th>Q3</th><th>标准差</th></tr></thead><tbody>");
        foreach (var group in report.Groups)
            foreach (var value in group.Numeric)
                Row(html, GroupName(record.Configuration, group), OutputLabel(record.Configuration, group.ModelId, value.Name), value.Count.ToString(),
                    Number(value.Minimum), Number(value.Maximum), Number(value.Mean), Number(value.Median),
                    Number(value.FirstQuartile), Number(value.ThirdQuartile), Number(value.PopulationStandardDeviation));
        html.Append("</tbody></table></div><h3>布尔统计</h3><div class=\"scroll\"><table><thead><tr><th>实验组</th><th>输出</th><th>True</th><th>False</th><th>True 比例</th></tr></thead><tbody>");
        foreach (var group in report.Groups)
            foreach (var value in group.Boolean)
                Row(html, GroupName(record.Configuration, group), OutputLabel(record.Configuration, group.ModelId, value.Name), value.TrueCount.ToString(), value.FalseCount.ToString(), Number(value.TrueRatio));
        html.Append("</tbody></table></div><h3>均值对照图（按模型及输出分别绘制）</h3>");
        foreach (var groups in report.Groups.GroupBy(g => g.ModelId))
            foreach (string output in groups.SelectMany(g => g.Numeric).Select(n => n.Name).Distinct(StringComparer.Ordinal))
                AppendMeans(html, record.Configuration, groups.ToArray(), output);
        AppendCorrelations(html, record, report);
    }

    private static void Row(StringBuilder html, params string[] values)
    {
        html.Append("<tr>");
        foreach (string value in values) html.Append("<td>").Append(Escape(value)).Append("</td>");
        html.Append("</tr>");
    }

    private static void AppendMeans(StringBuilder html, XylExperimentSessionState state, XylExperimentGroupStatistics[] groups, string output)
    {
        if (MeanChart(state, groups, output) is { } chart)
            html.Append(chart.ToString(SaveOptions.DisableFormatting));
    }

    private static void AppendCorrelations(StringBuilder html, XylExperimentRecord record, XylExperimentStatisticsResult report)
    {
        html.Append("<h3>Pearson 相关性</h3><p>相关不代表因果；常量或不足两个有效配对时无定义。</p><div class=\"scroll\"><table><thead><tr><th>实验组</th><th>输入</th><th>输出</th><th>配对</th><th>r</th></tr></thead><tbody>");
        foreach (var model in record.Configuration.Models)
        {
            var groups = report.Groups.Where(g => g.ModelId == model.InstanceId).ToDictionary(g => g.CaseIndex);
            foreach (string output in groups.Values.SelectMany(g => g.Numeric).Select(n => n.Name).Distinct(StringComparer.Ordinal))
                foreach (var c in XylExperimentMultivariate.Correlations(record.Result, model.InstanceId,
                    model.Model.Parameters.Where(p => !p.DefaultValue.IsBoolean).Select(p => p.Name), output))
                    Row(html, GroupName(record.Configuration, groups[c.CaseIndex]), c.Input, output, c.Count.ToString(),
                        c.Coefficient is double r ? Number(r) : "—");
        }
        html.Append("</tbody></table></div>");
    }
}