using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL05R01Browser
{
    [Fact]
    public void ExperimentSourcesShareIdentityAndSurviveSourceDeletion()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        string a = resources.CreateDirectory(temp.Root, "Supply"), b = resources.CreateDirectory(temp.Root, "Shared");
        string obj = resources.CreateXylStarterAsset(b, "Object", ProjectResourceKind.XylObject);
        string model = resources.CreateXylStarterAsset(b, "Model", ProjectResourceKind.XylModel);
        var session = new XylExperimentSession(); session.AddObject(resources, obj); session.AddModel(resources, model);
        string exp = resources.CreateXylExperiment("Experiment", new(session.State, XylExperimentLayout.Default), a);
        var catalog = new ProjectXylCatalog(resources);
        var branches = catalog.ProjectBranches(_ => true);
        var entry = Assert.Single(branches, p => p.Path == exp);
        Assert.Equal(new[] { model, obj }.OrderBy(p => p), entry.Children.Select(p => p.Path).OrderBy(p => p));
        Assert.Contains(branches, p => p.Path == obj); Assert.Contains(branches, p => p.Path == model);
        Assert.Equal(resources.ReadIdentity(obj), Assert.Single(catalog.References.ExperimentSources, r => r.SourcePath == exp && r.TargetPath == obj).TargetId);
        Assert.DoesNotContain(catalog.References.References, r => r.SourcePath == exp);
        Assert.Null(resources.InspectDeletionBlock([obj, model]));
        resources.DeleteMany([obj, model]);
        var after = new ProjectXylCatalog(resources);
        Assert.DoesNotContain(after.References.Issues, i => i.Path == exp);
        Assert.Collection(after.References.ExperimentSources.Where(r => r.SourcePath == exp),
            r => Assert.Null(r.TargetPath), r => Assert.Null(r.TargetPath));
        Assert.Empty(Assert.Single(after.ProjectBranches(_ => true), p => p.Path == exp).Children);
        var saved = resources.OpenXylExperiment(exp).Asset.Configuration;
        Assert.Single(saved.Objects); Assert.Single(saved.Models);
        session.RemoveObject(session.State.Objects[0].Object.Id); session.RemoveModel(session.State.Models[0].InstanceId);
        resources.UpdateXylExperiment(resources.ReadIdentity(exp)!.Value, new(session.State, XylExperimentLayout.Default));
        Assert.DoesNotContain(resources.InspectReferences().ExperimentSources, r => r.SourcePath == exp);
    }

    [Fact]
    public void MovingSourceModelPreservesIdentityAndUpdatesBothViews()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        string a = resources.CreateDirectory(temp.Root, "Supply"), b = resources.CreateDirectory(temp.Root, "Shared");
        string model = resources.CreateXylStarterAsset(a, "Model", ProjectResourceKind.XylModel);
        var session = new XylExperimentSession(); session.AddModel(resources, model);
        string exp = resources.CreateXylExperiment("Experiment", new(session.State, XylExperimentLayout.Default), a);
        var id = resources.ReadIdentity(model);
        string moved = resources.Move(model, b);
        Assert.Equal(id, resources.ReadIdentity(moved));
        var catalog = new ProjectXylCatalog(resources);
        Assert.Equal(moved, catalog.References.Find(id!.Value));
        Assert.Contains(catalog.Assets, n => n.Path == moved);
        Assert.DoesNotContain(catalog.Assets, n => n.Path == model);
        Assert.Equal(moved, Assert.Single(Assert.Single(catalog.ProjectBranches(_ => true), p => p.Path == exp).Children).Path);
        Assert.Null(resources.InspectDeletionBlock([moved]));
    }

    [Fact]
    public void WrongMaterialSourceTypeIsReportedWithoutBlockingDeletion()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        string parent = resources.CreateDirectory(temp.Root, "Supply");
        string model = resources.CreateXylStarterAsset(parent, "Model", ProjectResourceKind.XylModel);
        var session = new XylExperimentSession();
        session.AddObject(resources.ReadIdentity(model)!.Value, new(Guid.NewGuid(), "Wrong", []));
        string exp = resources.CreateXylExperiment("Experiment", new(session.State, XylExperimentLayout.Default), parent);
        var catalog = new ProjectXylCatalog(resources);
        Assert.Contains(catalog.References.Issues, i => i.Path == exp && i.Kind == ProjectReferenceIssueKind.WrongType);
        Assert.Empty(Assert.Single(catalog.ProjectBranches(_ => true), p => p.Path == exp).Children);
        Assert.Null(resources.InspectDeletionBlock([model]));
    }
    [Fact]
    public void RealModelReferenceStillBlocksDeletionAndIsNotAProvenanceLink()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        string source = resources.CreateXylMathModel("Double", XylMathModelJson.Deserialize(
            """{"name":"Double","inputs":{"x":3},"formulas":{"y":"x*2"},"outputs":["y"]}"""));
        Guid id = resources.ReadIdentity(source)!.Value;
        string caller = resources.CreateXylMathModel("Caller", XylMathModelJson.Deserialize($$$"""
            {"name":"Caller","inputs":{"x":3},"formulas":{"y":"Double(x)"},"outputs":["y"],"references":{"Double":"{{{id:D}}}"}}
            """));
        var session = new XylExperimentSession(); session.AddModel(resources, source);
        string exp = resources.CreateXylExperiment("Experiment", new(session.State, XylExperimentLayout.Default));
        var catalog = new ProjectXylCatalog(resources);
        Assert.Contains(catalog.References.References, r => r.SourcePath == caller && r.TargetPath == source);
        Assert.Contains(catalog.References.ExperimentSources, r => r.SourcePath == exp && r.TargetPath == source);
        Assert.Equal(source, Assert.Single(Assert.Single(catalog.ProjectBranches(_ => true), p => p.Path == caller).Children).Path);
        var preview = resources.InspectDeletionBlock([source]); Assert.NotNull(preview);
        Assert.Contains(Path.GetRelativePath(resources.Project.RootPath, caller), preview);
        Assert.DoesNotContain(Path.GetRelativePath(resources.Project.RootPath, exp), preview);
        Assert.Throws<InvalidOperationException>(() => resources.DeleteMany([source]));
        resources.DeleteMany([caller]); resources.DeleteMany([source]);
        Assert.False(File.Exists(source)); Assert.True(File.Exists(exp));
    }
}