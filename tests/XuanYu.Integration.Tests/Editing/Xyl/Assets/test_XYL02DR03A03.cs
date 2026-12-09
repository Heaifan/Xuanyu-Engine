using System.IO.Compression;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02DR03A03
{
    [Fact]
    public void ProjectSaveKeepsResultAndItsOwnConfiguration()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; var session = CreateSession(resources);
        var before = session.State; var result = XylExperimentRunner.Run(session.Plan());
        session.AcceptResult(before, result); session.Configure(77, 2, 100);
        string path = resources.CreateXylExperiment("Run", new(session.State, XylExperimentLayout.Default, result, before));
        var project = Path.GetDirectoryName(Path.GetDirectoryName(path)!)!;
        Assert.True(Directory.Exists(Path.Combine(project, "Objects")));
        Assert.Single(Directory.GetFiles(Path.Combine(project, "Objects"), "*.xylobj"));
        Assert.Equal(2, Directory.GetFiles(Path.Combine(project, "Models"), "*.xylmodel").Length);
        var reopened = resources.OpenXylExperiment(path).Asset;
        Assert.Equal(77, reopened.Configuration.Seed); Assert.Equal(42, reopened.ResultConfiguration!.Seed);
        Assert.Equal(8d, Assert.Single(reopened.Result!.Samples).Outputs!["y"].AsNumber());
        var restored = new XylExperimentSession(); restored.RestoreConfiguration(reopened.Configuration);
        restored.AcceptResult(reopened.ResultConfiguration, reopened.Result); Assert.True(restored.ResultIsStale);
        var modelPath = Directory.GetFiles(Path.Combine(project, "Models"), "*Root.xylmodel").Single();
        Assert.Equal(6d, resources.OpenXylModel(modelPath).Model.Evaluate()["y"].AsNumber());
    }

    [Fact]
    public void ZipAndJsonImportRestoreSamplesAndIndependentMaterials()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; var session = CreateSession(resources);
        var result = XylExperimentRunner.Run(session.Plan());
        string source = XylExperimentAssetJson.Serialize(new(session.State, XylExperimentLayout.Default, result));
        string zip = Path.Combine(temp.Root, "Demo.zip"), json = Path.Combine(temp.Root, "DemoJson.json");
        using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
        {
            Write(archive, "manifest.json", """{"format":"XYLabProject","version":1}""");
            Write(archive, "Experiments/Experiment.xylexperiment", source);
            Write(archive, "Reports/report.html", "<p>Experiment report</p>");
        }
        File.WriteAllText(json, source);
        foreach (string input in new[] { zip, json })
        {
            string path = resources.ImportFile(input, resources.Project.RootPath);
            var asset = resources.OpenXylExperiment(path).Asset;
            Assert.Null(asset.ResultConfiguration); Assert.Equal(8d, Assert.Single(asset.Result!.Samples).Outputs!["y"].AsNumber());
            Assert.NotEqual(session.State.Models[0].AssetId, asset.Configuration.Models[0].AssetId);
            var restored = new XylExperimentSession(); restored.RestoreConfiguration(asset.Configuration);
            Assert.Equal(8d, Assert.Single(XylExperimentRunner.Run(restored.Plan()).Samples).Outputs!["y"].AsNumber());
            Assert.Equal(6d, resources.LoadXylModel(asset.Configuration.Models[0].AssetId).Evaluate()["y"].AsNumber());
            if (input == zip) Assert.True(File.Exists(Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(path)!)!, "Reports", "report.html")));
        }
        Assert.Throws<IOException>(() => resources.ImportXylExperimentProject(zip));
    }

    private static XylExperimentSession CreateSession(ProjectResources resources)
    {
        var session = new XylExperimentSession();
        string obj = resources.CreateXylObject("Object", new(Guid.NewGuid(), "Object", [new(Guid.NewGuid(), "x", XylValue.FromNumber(4))]));
        string basic = resources.CreateXylMathModel("Double", XylMathModelJson.Deserialize(
            """{"name":"Double","inputs":{"x":3},"formulas":{"y":"x*2"},"outputs":["y"]}"""));
        Guid id = resources.ReadIdentity(basic)!.Value;
        string model = resources.CreateXylMathModel("Root", XylMathModelJson.Deserialize($$$"""
            {"name":"Root","inputs":{"x":3},"formulas":{"y":"Double(x)"},"outputs":["y"],"references":{"Double":"{{{id:D}}}"}}
            """));
        session.AddObject(resources, obj); session.AddModel(resources, model); return session;
    }

    private static void Write(ZipArchive archive, string path, string source)
    { using var writer = new StreamWriter(archive.CreateEntry(path).Open()); writer.Write(source); }
}