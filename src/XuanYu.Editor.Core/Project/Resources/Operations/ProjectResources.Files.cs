using System.Text;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public string CreateFile(string parent, string name)
    {
        string target = Destination(parent, ProjectFileFormats.CanonicalName(name.Trim()));
        RequireVacant(target);
        string content = Path.GetExtension(target).ToLowerInvariant() switch
        {
            ".txt" or ".md" => "",
            ".json" => "{}",
            XyrWorkflowExtension => XuanYu.Editor.Xyr.XyrWorkflowJson.Serialize([]),
            ".svg" => "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 100 100\"/>",
            _ => throw new ArgumentException("新建支持 TXT、MD、JSON、SVG、XYRWF；专业资源请使用对应编辑器。")
        };
        WriteFile(target, output => output.Write(Encoding.UTF8.GetBytes(content)), true);
        return target;
    }

    public string ImportFile(string source, string parent)
    {
        string path = Path.GetFullPath(source);
        if (!File.Exists(path) || (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("导入需要存在的普通文件。");
        if (IsXylExperimentProject(path)) return ImportXylExperimentProject(path);
        string target = Destination(parent, ProjectFileFormats.CanonicalName(Path.GetFileName(path)));
        RequireTransfer(path, target);
        CopyFile(path, target, true);
        return target;
    }

    public string ImportDirectory(string source, string parent)
    {
        string path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(source));
        if (!Directory.Exists(path) || (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("导入需要存在的普通目录。");
        string target = Destination(parent, Path.GetFileName(path));
        RequireTransfer(path, target);
        CopyEntry(path, target, true);
        return target;
    }

    public string Export(string source, string directory)
    {
        string path = EntryPath(source);
        string parent = Path.GetFullPath(directory);
        if (!Directory.Exists(parent) || Inside(Project.RootPath, parent))
            throw new ArgumentException("请选择项目外的已有目录；项目内请使用复制。");
        string target = Path.Combine(parent, Path.GetFileName(path));
        RequireTransfer(path, target);
        CopyEntry(path, target, false);
        return target;
    }

    private static void CopyFile(string source, string target, bool register)
    {
        using var input = File.OpenRead(source);
        WriteFile(target, input.CopyTo, register);
    }

    private static void WriteFile(string target, Action<Stream> write, bool register)
    {
        var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write);
        try
        {
            using (output) write(output);
            if (register) AssetIdentityFile.Create(target);
        }
        catch
        {
            File.Delete(target);
            if (register) File.Delete(AssetIdentityFile.Sidecar(target));
            throw;
        }
    }
}