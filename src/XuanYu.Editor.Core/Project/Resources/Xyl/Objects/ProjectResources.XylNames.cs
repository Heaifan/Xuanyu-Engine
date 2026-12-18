using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    private static string XylRenamedSource(string path, string target)
    {
        var item = XylExperimentJson.DeserializeObject(File.ReadAllText(path));
        return XylExperimentJson.SerializeObject(item with { Name = Path.GetFileNameWithoutExtension(target) });
    }

    private static string? XylRenamedMathSource(string source, string target)
    {
        var definition = XylMathModelJson.ReadIfUnified(source);
        if (definition is null) return null;
        string name = Path.GetFileNameWithoutExtension(target);
        return definition.Name == name ? null : XylMathModelJson.Serialize(definition with { Name = name });
    }

    private static void MoveRegisteredFile(string path, string target, string? sourceJson)
    {
        EnsureIdentity(path);
        File.Move(path, target);
        try { File.Move(AssetIdentityFile.Sidecar(path), AssetIdentityFile.Sidecar(target)); }
        catch { File.Move(target, path); throw; }
        if (sourceJson is null) return;
        try { WriteXylSource(target, sourceJson); }
        catch
        {
            File.Move(AssetIdentityFile.Sidecar(target), AssetIdentityFile.Sidecar(path));
            File.Move(target, path);
            throw;
        }
    }

    private static void WriteXylSource(string path, string source)
    {
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { File.WriteAllText(temporary, source); File.Move(temporary, path, true); }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}