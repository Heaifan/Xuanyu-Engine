using XuanYu.World.Xys;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public string Rename(string source, string name)
    {
        string path = EntryPath(source);
        string next = ProtectedRenameName(path, name);
        if (next == Path.GetFileName(path)) return path;
        return Move(path, Path.GetDirectoryName(path)!, next);
    }

    public string Move(string source, string parent, string? name = null)
    {
        string path = EntryPath(source);
        string next = TypedMoveName(path, name ?? Path.GetFileName(path));
        if (File.Exists(path) && Path.GetExtension(path).ToLowerInvariant() == ProjectFileFormats.CanonicalExtension(path))
            next = ProjectFileFormats.CanonicalName(next);
        string target = Destination(parent, next);
        if (target == path && File.Exists(path) && IsTypedAsset(path)) return path;
        string? sourceJson = File.Exists(path) ? ProjectFileFormats.CanonicalExtension(target) switch
        {
            XylObjectExtension => XylRenamedSource(path, target),
            XylModelExtension => XylRenamedMathSource(File.ReadAllText(path), target),
            XysAssetDocument.Extension => XysRenamedSource(path, target),
            _ => null
        } : null;
        return MoveEntry(path, target, sourceJson);
    }

    private string MoveEntry(string path, string target, string? sourceJson)
    {
        RequireTransfer(path, target);
        RequireReferenceMove(path, target);
        if (Directory.Exists(path))
        {
            var entries = InspectTree(path).ToArray();
            foreach (var entry in entries.Where(e => !e.Directory)) EnsureIdentity(entry.Path);
            Directory.Move(path, target);
        }
        else
        {
            MoveRegisteredFile(path, target, sourceJson);
        }
        return target;
    }

    public string Copy(string source, string parent, string? name = null)
    {
        string path = EntryPath(source);
        string next = name ?? Path.GetFileName(path);
        if (File.Exists(path) && (ProjectResourceTypes.IsXylModel(ProjectResourceTypes.Classify(Path.GetFileName(path), false)) ||
            ProjectFileFormats.CanonicalExtension(path) == XyrWorkflowExtension))
            next = TypedMoveName(path, next);
        string target = Destination(parent, File.Exists(path) ? ProjectFileFormats.CanonicalName(next) : next);
        RequireTransfer(path, target);
        CopyEntry(path, target, true, true);
        return target;
    }

    public void Delete(string source) => DeleteMany([source]);

    private static void EnsureIdentity(string path)
    {
        if (ReadRegistered(path) is null) AssetIdentityFile.Create(path);
    }

    private static void CopyEntry(string source, string target, bool register, bool newDefinition = false)
    {
        if (!Directory.Exists(source)) { CopyEntryFile(source, target, register, newDefinition); return; }
        var entries = InspectTree(source).ToArray();
        Directory.CreateDirectory(target);
        try
        {
            CopyFolderBinding(source, target);
            foreach (var entry in entries)
            {
                string next = Path.Combine(target, Path.GetRelativePath(source, entry.Path));
                if (entry.Directory)
                {
                    Directory.CreateDirectory(next);
                    CopyFolderBinding(entry.Path, next);
                }
                else CopyEntryFile(entry.Path, register ? ProjectFileFormats.CanonicalName(next) : next, register, newDefinition);
            }
        }
        catch { Directory.Delete(target, true); throw; }
    }

    private static void CopyFolderBinding(string source, string target)
    {
        string metadata = Path.Combine(source, FolderBindingFile.Name);
        if (File.Exists(metadata)) File.Copy(metadata, Path.Combine(target, FolderBindingFile.Name));
    }
}