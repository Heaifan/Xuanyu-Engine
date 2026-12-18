using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYAAssetBrowse
{
    [Fact]
    public void MotionFilterSeparatesAssetsAndFollowsReferencedAnimation()
    {
        var directory=Directory.CreateTempSubdirectory("xya-motion-");
        try
        {
            var library=new VectorAssetLibrary(directory.FullName);
            var part=new XyvDocument();
            const string start="<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><rect x='10' y='10' width='20' height='20'>";
            const string end="</rect></svg>";
            part.ApplySource(start+end);
            string still=library.SaveTyped("","Still",part);
            part.ApplySource(start+"<animate attributeName='x' from='10' to='50' dur='2s' fill='freeze'/>"+end);
            string moving=library.SaveTyped("","Moving",part);
            var assembly=XyvDocument.CreateSymbol(SymbolDocumentKind.Composite);
            assembly.AddReference(library,library.GetOrCreateId(still));
            assembly.AddReference(library,library.GetOrCreateId(moving));
            string mixed=library.SaveTyped("","Mixed",assembly);
            var entries=library.BrowseFolder(VectorAssetLibrary.Elements);
            Assert.Equal(still,Assert.Single(library.FilterByMotion(entries,false)));
            Assert.Equal(moving,Assert.Single(library.FilterByMotion(entries,true)));
            Assert.Equal(2,library.FilterByMotion(entries,null).Count);
            var combos=library.BrowseFolder(VectorAssetLibrary.Composites);
            Assert.Equal(mixed,Assert.Single(library.FilterByMotion(combos,true)));
            part.ApplySource(start+end); library.Update(moving,part);
            Assert.Equal(mixed,Assert.Single(library.FilterByMotion(combos,false)));
        }
        finally { directory.Delete(true); }
    }

    [Fact]
    public void BrowsingIncludesDescendantsButNotSiblingFoldersOrLegacyAssets()
    {
        var directory=Directory.CreateTempSubdirectory("xya-browse-");
        try
        {
            var library=new VectorAssetLibrary(directory.FullName); library.EnsureTypedRoots();
            var parent=library.CreateFolder(VectorAssetLibrary.Composites,"旗帜");
            var child=library.CreateFolder(parent,"亚洲");
            var sibling=library.CreateFolder(VectorAssetLibrary.Composites,"旗帜备份");
            string Add(string folder,string name)
            {
                string path=Path.Combine(directory.FullName,folder,name+".svg"); File.WriteAllText(path,"<svg/>"); return path;
            }
            var china=Add(child,"中国"); var vietnam=Add(parent,"越南"); var other=Add(sibling,"其他");
            Add(VectorAssetLibrary.Elements,"五角星"); Add("","旧资产");
            var all=library.BrowseFolder(VectorAssetLibrary.Composites);
            Assert.Equal(3,all.Count); Assert.Contains(china,all); Assert.Contains(vietnam,all); Assert.Contains(other,all);
            var local=library.BrowseFolder(parent);
            Assert.Equal(2,local.Count); Assert.DoesNotContain(other,local);
            Assert.Equal(china,Assert.Single(library.BrowseFolder(parent,"中国")));
            Assert.Single(library.BrowseFolder(VectorAssetLibrary.Elements));
            Assert.Empty(library.BrowseFolder(parent,"不存在"));
        }
        finally { directory.Delete(true); }
    }
}