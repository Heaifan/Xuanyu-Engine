using System.Text;

namespace XuanYu.Editor.Xya;

public enum ProjectPreviewKind { Object, Json, Scene, Terrain, Vector, Image, Text, Other, Manifest }

public sealed record ProjectPreviewText(string Text, bool Truncated, string EncodingName);

public static class ProjectPreviewData
{
    public const int TextLimit = 32768;
    public const long JsonLimit = 4 * 1024 * 1024;

    public static ProjectPreviewKind Kind(ProjectFileNode node) => node.Kind switch
    {
        ProjectResourceKind.XylObject => ProjectPreviewKind.Object,
        ProjectResourceKind.Json or ProjectResourceKind.XylExperiment => ProjectPreviewKind.Json,
        ProjectResourceKind.Scene => ProjectPreviewKind.Scene,
        ProjectResourceKind.Vector => ProjectPreviewKind.Vector,
        ProjectResourceKind.Image => ProjectPreviewKind.Image,
        ProjectResourceKind.Text or ProjectResourceKind.IdentityMetadata => ProjectPreviewKind.Text,
        ProjectResourceKind.ProjectManifest => ProjectPreviewKind.Manifest,
        _ when Path.GetExtension(node.Name).Equals(".xymap", StringComparison.OrdinalIgnoreCase) => ProjectPreviewKind.Terrain,
        _ when Path.GetExtension(node.Name).Equals(".xyproject", StringComparison.OrdinalIgnoreCase) => ProjectPreviewKind.Json,
        _ => ProjectPreviewKind.Other
    };

    public static ProjectPreviewText ReadText(string path)
    {
        using var reader = new StreamReader(path, Encoding.UTF8, true);
        char[] buffer = new char[TextLimit + 1];
        int count = reader.ReadBlock(buffer, 0, buffer.Length);
        return new(new string(buffer, 0, Math.Min(count, TextLimit)), count > TextLimit, reader.CurrentEncoding.WebName);
    }

    public static ProjectPreviewText Limit(string text) => new(
        text.Length > TextLimit ? text[..TextLimit] : text, text.Length > TextLimit, "");
}