using System.Text;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    private string CreateExperimentProject(string name, XylExperimentAsset asset, bool rebind,
        string? report = null, string? csv = null, string? svg = null)
    {
        name = ProjectFileFormats.CanonicalName(name.Trim());
        if (name.EndsWith(XylExperimentExtension, StringComparison.OrdinalIgnoreCase))
            name = name[..^XylExperimentExtension.Length];
        name = ProjectResourcePaths.FolderName(name);
        string simulation = EnsureStarterFolder(Project.RootPath, "Simulation");
        string projects = EnsureStarterFolder(simulation, "Experiments");
        string project = Destination(projects, name);
        RequireVacant(project);
        Directory.CreateDirectory(project);
        try
        {
            string objects = EnsureStarterFolder(project, "Objects"), models = EnsureStarterFolder(project, "Models");
            string experiments = EnsureStarterFolder(project, "Experiments"), reports = EnsureStarterFolder(project, "Reports");
            var materialState = WriteExperimentMaterials(asset.Configuration, objects, models, rebind);
            if (rebind) asset = asset with { Configuration = materialState };
            string path = Destination(experiments, name + XylExperimentExtension);
            WriteExperimentText(path, XylExperimentAssetJson.Serialize(asset));
            if (report is not null) WriteExperimentText(Destination(reports, "report.html"), report);
            if (csv is not null) WriteExperimentText(Destination(reports, "raw.csv"), csv);
            if (svg is not null) WriteExperimentText(Destination(reports, "summary.svg"), svg);
            return path;
        }
        catch
        {
            Directory.Delete(project, true);
            throw;
        }
    }

    private static void WriteExperimentText(string path, string source) =>
        WriteFile(path, output => output.Write(Encoding.UTF8.GetBytes(source)), true);
}