using Xunit;

namespace XuanYu.World.Tests;

public sealed class XyaCaseSensitiveFileSystemFactAttribute : FactAttribute
{
    public XyaCaseSensitiveFileSystemFactAttribute()
    {
        if (!XyaCaseSensitiveFileSystem.IsAvailable) Skip = XyaCaseSensitiveFileSystem.SkipReason;
    }
}

public sealed class XyaCaseSensitiveFileSystemTheoryAttribute : TheoryAttribute
{
    public XyaCaseSensitiveFileSystemTheoryAttribute()
    {
        if (!XyaCaseSensitiveFileSystem.IsAvailable) Skip = XyaCaseSensitiveFileSystem.SkipReason;
    }
}

internal static class XyaCaseSensitiveFileSystem
{
    public const string SkipReason = "测试临时目录的文件系统不区分大小写，无法复现该迁移条件。";
    private static readonly Lazy<bool> Available = new(Probe);
    public static bool IsAvailable => Available.Value;

    private static bool Probe()
    {
        using var temp = new TestAssetProject();
        File.WriteAllText(Path.Combine(temp.Root, "CaseProbe"), "");
        return !File.Exists(Path.Combine(temp.Root, "caseprobe"));
    }
}
