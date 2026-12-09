using System.IO.Compression;
using System.Xml.Linq;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02DR03C
{
    [Fact]
    public void ReportsUseActualHistoricalSamplesAndNotTheEditedDraft()
    {
        var asset = RunAsset();
        string csv = XylExperimentReport.Csv(asset), html = XylExperimentReport.Html(asset, "线性 & <对照>");
        Assert.Contains("<title>线性 &amp; &lt;对照&gt;</title>", html);
        Assert.Contains("<h1>线性 &amp; &lt;对照&gt;</h1>", html);
        Assert.Contains("\"output:y\"", csv);
        Assert.Contains(",\"4\",\"8\",\"success\",\"\"", csv);
        Assert.Contains(",\"7\",\"14\",\"success\",\"\"", csv);
        Assert.Contains("\"'=Baseline\"", csv);
        Assert.Contains("\"Object \"\"A\"\"\"", csv);
        Assert.DoesNotContain("UnrunDraft", csv);
        Assert.Contains("<td>8</td>", html); Assert.Contains("<td>14</td>", html);
        Assert.Contains("UnrunDraft", html); Assert.Contains("<svg", html);
        Assert.Contains("&lt;script&gt;", html); Assert.DoesNotContain("<script>", html);
        var svg = XElement.Parse(XylExperimentReport.SvgSummary(asset));
        XNamespace ns = "http://www.w3.org/2000/svg";
        Assert.Equal(2, svg.Elements(ns + "svg").Count());
        Assert.Contains(svg.Descendants(ns + "text"), e => e.Value == "8");
        Assert.Contains(svg.Descendants(ns + "text"), e => e.Value == "14");
    }

    [Fact]
    public void ZipContainsFreshReportsAndRealImportPreservesThem()
    {
        using var first = new TestAssetProject(); using var second = new TestAssetProject(); using var output = new TestAssetProject();
        var source = new ProjectContext(); source.Create(first.Root, "Source");
        var target = new ProjectContext(); target.Create(second.Root, "Target");
        var asset = RunAsset(); string zip = source.Resources!.ExportXylExperimentProject(Path.Combine(output.Root, "Report.zip"), asset, "原实验名称");
        string html, csv, svg;
        using (var archive = ZipFile.OpenRead(zip))
        {
            html = Read(archive, "Reports/report.html"); csv = Read(archive, "Reports/raw.csv"); svg = Read(archive, "Reports/summary.svg");
            Assert.Equal(XylExperimentReport.Html(asset, "原实验名称"), html);
            Assert.Contains("<title>原实验名称</title>", html); Assert.Contains("<h1>原实验名称</h1>", html); Assert.Equal(XylExperimentReport.Csv(asset), csv);
            Assert.Equal(XylExperimentReport.SvgSummary(asset), svg);
        }
        var resources = target.Resources!;
        string path = resources.ImportFile(zip, resources.Project.RootPath);
        var restored = resources.OpenXylExperiment(path).Asset;
        Assert.Equal(14d, Assert.Single(restored.Result!.Samples).Outputs!["y"].AsNumber());
        Assert.Single(restored.History!);
        string reports = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(path)!)!, "Reports");
        Assert.Equal(html, File.ReadAllText(Path.Combine(reports, "report.html")));
        Assert.Equal(csv, File.ReadAllText(Path.Combine(reports, "raw.csv")));
        Assert.Equal(svg, File.ReadAllText(Path.Combine(reports, "summary.svg")));
    }

    [Fact]
    public void DraftReportAndStandaloneArtifactDoNotInventSamplesOrOverwrite()
    {
        using var project = new TestAssetProject(); using var output = new TestAssetProject();
        var context = new ProjectContext(); context.Create(project.Root, "Project"); var resources = context.Resources!;
        var session = new XylExperimentSession(); var asset = new XylExperimentAsset(session.State, XylExperimentLayout.Default);
        string csv = XylExperimentReport.Csv(asset);
        Assert.Single(csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries));
        Assert.Contains("尚无运行结果", XylExperimentReport.Html(asset, "未命名实验"));
        string path = Path.Combine(output.Root, "Report.csv");
        resources.ExportXylExperimentArtifact(path, stream => stream.Write(System.Text.Encoding.UTF8.GetBytes(csv)));
        Assert.Throws<IOException>(() => resources.ExportXylExperimentArtifact(path, stream => stream.WriteByte(0)));
        Assert.Equal(csv, File.ReadAllText(path));
    }

    private static XylExperimentAsset RunAsset()
    {
        var session = new XylExperimentSession(); var history = new XylExperimentHistory();
        Guid objectId = Guid.NewGuid(), propertyId = Guid.NewGuid(), modelId = Guid.NewGuid();
        session.AddObject(Guid.NewGuid(), new(objectId, "Object \"A\"", [new(propertyId, "x", XylValue.FromNumber(4))]));
        var model = XylCompiledMathModel.Compile(XylMathModelJson.Deserialize("""{"name":"Double","inputs":{"x":1},"formulas":{"y":"x*2"},"outputs":["y"]}"""));
        session.AddModel(new(modelId, "Double", model));
        Run(session, history); history.Rename(history.Active!.Info.Id, "=Baseline");
        session.SetProperty(objectId, propertyId, XylValue.FromNumber(7)); session.RenameObject(objectId, "<script>second</script>");
        Run(session, history); session.RenameObject(objectId, "UnrunDraft");
        return history.Capture(session, XylExperimentLayout.Default);
    }

    private static void Run(XylExperimentSession session, XylExperimentHistory history)
    {
        var result = XylExperimentRunner.Run(session.Plan());
        history.Append(session.State, result, DateTimeOffset.UnixEpoch); session.AcceptResult(session.State, result);
    }

    private static string Read(ZipArchive archive, string path)
    { using var reader = new StreamReader(archive.GetEntry(path)!.Open()); return reader.ReadToEnd(); }
}