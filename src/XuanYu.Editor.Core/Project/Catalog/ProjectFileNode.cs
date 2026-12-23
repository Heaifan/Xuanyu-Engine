using System.Text.Json;

namespace XuanYu.Editor.Xya;

public sealed record ProjectFileNode(string Path, string Name, bool IsDirectory,
    long Bytes, IReadOnlyList<ProjectFileNode> Children)
{
    public ProjectResourceKind Kind => ProjectResourceTypes.Classify(Name, IsDirectory);
    public ProjectAssetKind AssetKind => ProjectAssetClassification.Classify(this);
    public bool IsXysPackage { get; init; }
    public FolderSystem? ExplicitFolderBinding { get; init; }

    internal static bool HasXysFormat(string path)
    {
        try
        {
            using var json = JsonDocument.Parse(File.ReadAllText(path));
            return json.RootElement.ValueKind == JsonValueKind.Object && json.RootElement.TryGetProperty("format", out var format) &&
                format.ValueKind == JsonValueKind.String && format.GetString() == "XYS";
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException) { return false; }
    }

    public int FileCount => IsDirectory ? Children.Sum(node => node.FileCount) : 1;
    public int DirectoryCount => IsDirectory ? 1 + Children.Sum(node => node.DirectoryCount) : 0;
    public IEnumerable<ProjectFileNode> Descendants()
    {
        foreach (var child in Children)
        {
            yield return child;
            foreach (var nested in child.Descendants()) yield return nested;
        }
    }
}