using System.Text.Json;

namespace XuanYu.Editor.Xya;

public enum FolderSystem { Xys, Xyl, Xyr, Xyv }

internal static class FolderBindingFile
{
    public const string Name = ".xyfolder";

    public static FolderSystem? Read(string directory)
    {
        string path = Path.Combine(directory, Name);
        if (!File.Exists(path)) return null;
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new IOException($"目录绑定不支持链接：{path}");
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            if (document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("system", out var system) &&
                system.ValueKind == JsonValueKind.String)
                return system.GetString() switch
                {
                    "XYS" => FolderSystem.Xys, "XYL" => FolderSystem.Xyl,
                    "XYR" => FolderSystem.Xyr, "XYV" => FolderSystem.Xyv, _ => throw new InvalidDataException($"无效目录绑定：{path}")
                };
            throw new InvalidDataException($"无效目录绑定：{path}");
        }
        catch (JsonException error) { throw new InvalidDataException($"无效目录绑定：{path}", error); }
    }

    public static void Write(string directory, FolderSystem? system)
    {
        string path = Path.Combine(directory, Name);
        _ = Read(directory);
        if (system is null) { File.Delete(path); return; }
        string value = system.Value switch
        {
            FolderSystem.Xys => "XYS", FolderSystem.Xyl => "XYL", FolderSystem.Xyr => "XYR", FolderSystem.Xyv => "XYV",
            _ => throw new ArgumentOutOfRangeException(nameof(system))
        };
        File.WriteAllText(path, JsonSerializer.Serialize(new { system = value }));
    }
}