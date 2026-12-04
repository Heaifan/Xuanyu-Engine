namespace XuanYu.Editor.Xya;

internal static class AssetIdentityFile
{
    public const string Suffix = ".asset-id";
    public static string Sidecar(string path) => path + Suffix;

    public static Guid Read(string path) => Guid.TryParse(File.ReadAllText(path), out var id) && id != Guid.Empty
        ? id : throw new InvalidDataException($"无效资产身份：{path}");

    public static Guid GetOrCreate(string path)
    {
        string meta = Sidecar(path);
        return File.Exists(meta) ? Read(meta) : Create(path);
    }

    public static Guid Create(string path)
    {
        string meta = Sidecar(path);
        var id = Guid.NewGuid();
        using var writer = new StreamWriter(new FileStream(meta, FileMode.CreateNew, FileAccess.Write));
        writer.Write(id.ToString("D"));
        return id;
    }
}