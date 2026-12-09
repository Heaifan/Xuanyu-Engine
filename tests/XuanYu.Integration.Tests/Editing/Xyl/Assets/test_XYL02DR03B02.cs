using System.IO.Compression;
using System.Text.Json;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02DR03B02
{
    [Fact]
    public void BothFormatsRestoreActualRunsHistoryAndLayoutInAnotherProject()
    {
        using var a = new TestAssetProject(); using var b = new TestAssetProject();
        using var output = new TestAssetProject();
        var first = new ProjectContext(); first.Create(a.Root, "Source");
        var second = new ProjectContext(); second.Create(b.Root, "Target");
        var source = first.Resources!; var target = second.Resources!;
        var session = Session(source); var history = new XylExperimentHistory();
        Run(session, history); var firstId = history.Active!.Info.Id;
        history.Rename(firstId, "基线"); history.SetPinned(firstId, true);
        session.Configure(77, 2, 100); Run(session, history);
        var layout = new XylExperimentLayout(true, 1, .4, .6,
            [new(false, session.State.Objects[0].Object.Id, 120, 80)]);
        var asset = history.Capture(session, layout);
        foreach (string name in new[] { "Result.zip", "ResultJson.json" })
        {
            string file = source.ExportXylExperimentProject(Path.Combine(output.Root, name), asset);
            string imported = target.ImportFile(file, target.Project.RootPath);
            var restored = target.OpenXylExperiment(imported).Asset;
            var records = new XylExperimentHistory(); records.Restore(restored);
            Assert.Equal(2, records.Records.Count);
            Assert.Equal(history.Active!.Info.Id, records.Active!.Info.Id);
            Assert.Equal(2, records.Active.Result.Samples.Count);
            Assert.Equal(layout.Positions, restored.Layout.Positions);
            Assert.Equal(.6, restored.Layout.GraphRatio);
            records.Select(firstId); Assert.True(records.Active!.Info.Pinned);
            Assert.Equal("基线", records.Active.Info.Name);
            Assert.Equal(8d, Assert.Single(records.Active.Result.Samples).Outputs!["y"].AsNumber());
            var rerun = new XylExperimentSession(); rerun.RestoreConfiguration(restored.Configuration);
            Assert.All(XylExperimentRunner.Run(rerun.Plan()).Samples, s => Assert.Equal(8d, s.Outputs!["y"].AsNumber()));
        }
    }

    [Fact]
    public void ZipContainsUsableModelDependenciesAndDoesNotOverwrite()
    {
        using var temp = new TestAssetProject(); using var output = new TestAssetProject();
        var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; var session = Session(resources);
        var asset = new XylExperimentAsset(session.State, XylExperimentLayout.Default);
        string path = resources.ExportXylExperimentProject(Path.Combine(output.Root, "Run.zip"), asset);
        using (var archive = ZipFile.OpenRead(path))
        {
            var models = archive.Entries.Where(e => e.FullName.EndsWith(".xylmodel", StringComparison.Ordinal)).ToArray();
            Assert.Equal(2, models.Length);
            var ids = models.ToDictionary(e => Guid.Parse(Read(archive, e.FullName + ".asset-id")), e => Read(archive, e.FullName));
            var root = models.Single(e => e.Name.EndsWith("Root.xylmodel", StringComparison.Ordinal));
            var definition = XylMathModelJson.Deserialize(Read(archive, root.FullName));
            var model = XylCompiledMathModel.Compile(definition, id => XylCompiledMathModel.Compile(XylMathModelJson.Deserialize(ids[id])));
            Assert.Equal(6d, model.Evaluate()["y"].AsNumber());
            Assert.Single(archive.Entries, e => e.FullName.EndsWith(".xylobj", StringComparison.Ordinal));
            using var manifest = JsonDocument.Parse(Read(archive, "manifest.json"));
            Assert.Equal("XYLabProject", manifest.RootElement.GetProperty("format").GetString());
        }
        byte[] before = File.ReadAllBytes(path);
        Assert.Throws<IOException>(() => resources.ExportXylExperimentProject(path, asset));
        Assert.Equal(before, File.ReadAllBytes(path));
    }

    private static XylExperimentSession Session(ProjectResources resources)
    {
        string obj = resources.CreateXylObject("Object", new(Guid.NewGuid(), "Object", [new(Guid.NewGuid(), "x", XylValue.FromNumber(4))]));
        string child = resources.CreateXylMathModel("Double", XylMathModelJson.Deserialize(
            """{"name":"Double","inputs":{"x":3},"formulas":{"y":"x*2"},"outputs":["y"]}"""));
        Guid id = resources.ReadIdentity(child)!.Value;
        string root = resources.CreateXylMathModel("Root", XylMathModelJson.Deserialize($$$"""
            {"name":"Root","inputs":{"x":3},"formulas":{"y":"Double(x)"},"outputs":["y"],"references":{"Double":"{{{id:D}}}"}}
            """));
        var session = new XylExperimentSession(); session.AddObject(resources, obj); session.AddModel(resources, root);
        return session;
    }

    private static void Run(XylExperimentSession session, XylExperimentHistory history)
    {
        var result = XylExperimentRunner.Run(session.Plan());
        history.Append(session.State, result, DateTimeOffset.UtcNow); session.AcceptResult(session.State, result);
    }

    private static string Read(ZipArchive archive, string path)
    { using var reader = new StreamReader(archive.GetEntry(path)!.Open()); return reader.ReadToEnd(); }
}