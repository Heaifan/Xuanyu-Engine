using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02D02BGraphicsStorage
{
    [Fact]
    public void ProjectGraphicsUsesSharedIdentityAndProjectFileOperations()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        var library = resources.Graphics;
        Assert.Same(library, resources.Graphics);
        var shape = new XyvDocument(); shape.AddRectangle(40, 40, 20, 10);
        string part = library.SaveTyped("", "Part", shape); Guid id = library.GetOrCreateId(part);
        Assert.Equal(id, resources.ReadIdentity(part));
        var composite = XyvDocument.CreateSymbol(SymbolDocumentKind.Composite);
        composite.AddReference(library, id); string symbol = library.SaveTyped("", "Symbol", composite);
        Assert.Throws<InvalidOperationException>(() => library.Delete(part));
        string folder = library.CreateFolder(VectorAssetLibrary.Elements, "Parts");
        string moved = library.Move(part, folder, "NewPart");
        Assert.Equal(id, resources.ReadIdentity(moved)); Assert.Equal(moved, library.Find(id));
        using (var resolved = library.OpenResolved(symbol)) Assert.True(resolved.Length > 0);
        Assert.Throws<IOException>(() => library.DeleteEmptyFolder(folder));
        library.Delete(symbol); library.Delete(moved); library.DeleteEmptyFolder(folder);
        Assert.Null(library.Find(id));
        Assert.False(Directory.Exists(VectorAssetLibrary.ForProject(temp.Root).DirectoryPath));
    }
}