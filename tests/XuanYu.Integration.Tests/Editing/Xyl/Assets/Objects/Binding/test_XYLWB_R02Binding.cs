using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYLWB_R02Binding
{
    [Fact]
    public void BoundObjectReadsCurrentTemplateButExperimentKeepsSnapshot()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Binding"); var resources = context.Resources!;
        var (property, template, templatePath) = CreateTemplate(resources, temp.Root);
        var definition = new XylExperimentObject(Guid.NewGuid(), "Supply", []) { XysTemplateId = template };
        string path = resources.CreateXylObject("Supply", definition);
        var raw = XylExperimentJson.DeserializeObject(File.ReadAllText(path));
        Assert.Equal(template, raw.XysTemplateId); Assert.Empty(raw.Properties);
        var first = resources.OpenXylObject(path);
        var hp = Assert.Single(first.Object.Properties);
        Assert.Equal("stock", hp.Name); Assert.Equal(1000d, hp.Value.AsNumber());
        Assert.Equal("kg", hp.Unit);
        var fields = resources.ReadXylBoundFields(template);
        Assert.Equal(2, fields.Count);
        Assert.Null(Assert.Single(fields, f => f.Name == "label").Value);
        var session = new XylExperimentSession(); session.AddObject(resources, path);
        string experiment = resources.CreateXylExperiment("Run", new(session.State, XylExperimentLayout.Default));
        Assert.Null(Assert.Single(session.State.Objects).Object.XysTemplateId);
        string original = File.ReadAllText(experiment);
        resources.UpdateXysAsset(property, Stock(10));
        var second = Assert.Single(resources.OpenXylObject(path).Object.Properties);
        Assert.Equal(hp.Id, second.Id); Assert.Equal(10d, second.Value.AsNumber());
        Assert.Equal(1000d, Assert.Single(resources.OpenXylExperiment(experiment).Asset.Configuration.Objects)
            .Object.Properties.Single().Value.AsNumber());
        Assert.Equal(original, File.ReadAllText(experiment));
        Assert.Contains(resources.InspectReferences().References, r => r.SourcePath == path && r.TargetId == template);
        Assert.Throws<InvalidOperationException>(() => resources.Delete(templatePath));
    }

    [Fact]
    public void IndependentAssetIsCompatibleAndBindingCannotBeChangedByUpdate()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Binding"); var resources = context.Resources!;
        var (property, template, _) = CreateTemplate(resources, temp.Root);
        var item = new XylExperimentObject(Guid.NewGuid(), "Detached", []);
        string independent = resources.CreateXylObject("Detached", item);
        Assert.DoesNotContain("xysTemplateId", File.ReadAllText(independent));
        var opened = resources.OpenXylObject(independent);
        Assert.Equal(item.Id, opened.Object.Id); Assert.Null(opened.Object.XysTemplateId);
        Assert.Throws<InvalidOperationException>(() => resources.UpdateXylObject(opened.AssetId,
            opened.Object with { XysTemplateId = template }));
        Assert.Throws<InvalidDataException>(() => resources.CreateXylObject("Invalid", item with { XysTemplateId = property }));
    }

    [Fact]
    public void ReconcileReprojectsBoundObjectsAndSaveAsDetachesThem()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Binding"); var resources = context.Resources!;
        var (property, template, _) = CreateTemplate(resources, temp.Root);
        string path = resources.CreateXylObject("Bound", new(Guid.NewGuid(), "Bound", []) { XysTemplateId = template });
        var document = new XylObjectEditDocument(); var assets = new XylObjectAssets(resources, document);
        Guid id = assets.Open(path);
        resources.UpdateXysAsset(property, Stock(30));
        Assert.True(assets.Reconcile());
        Assert.Equal(30d, Assert.Single(document.Get(id).Properties).Value.AsNumber());
        var copy = assets.SaveAs(id, "Independent");
        Assert.Null(resources.OpenXylObject(copy.Path).Object.XysTemplateId);
        Assert.Equal(30d, Assert.Single(resources.OpenXylObject(copy.Path).Object.Properties).Value.AsNumber());
    }

    private static (Guid Property, Guid Template, string TemplatePath) CreateTemplate(ProjectResources resources, string root)
    {
        string folder = resources.CreateDirectory(root, "Supply");
        string property = resources.CreateXysAsset(folder, "Stock", Stock(1000));
        Guid propertyId = resources.ReadIdentity(property)!.Value;
        string text = resources.CreateXysAsset(folder, "Label", Asset("property", "property.label", "label",
            "\"type\":\"String\",\"default\":\"station\""));
        Guid labelId = resources.ReadIdentity(text)!.Value;
        string component = resources.CreateXysAsset(folder, "Storage", Asset("component", "cmp.storage", "Storage",
            $"\"properties\":[{{\"ref\":\"{propertyId:D}\"}},{{\"ref\":\"{labelId:D}\"}}]"));
        Guid componentId = resources.ReadIdentity(component)!.Value;
        string template = resources.CreateXysAsset(folder, "Station", Asset("template", "tpl.station", "Station",
            $"\"components\":[{{\"ref\":\"{componentId:D}\"}}]"));
        return (propertyId, resources.ReadIdentity(template)!.Value, template);
    }

    private static XysAssetDocument Stock(int value) => Asset("property", "property.stock", "stock",
        $"\"type\":\"Int32\",\"default\":{value},\"unit\":\"kg\"");
    private static XysAssetDocument Asset(string kind, string id, string name, string fields) =>
        XysAssetDocument.Parse($$"""{"format":"XYS","version":"0.3.0","kind":"{{kind}}","definition":{"id":"{{id}}","name":"{{name}}",{{fields}} } }""");
}