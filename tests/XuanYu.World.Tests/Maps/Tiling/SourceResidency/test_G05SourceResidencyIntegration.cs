using System.Numerics;
using Xunit;
using XuanYu.Editor.Pages;
using XuanYu.World.Maps;

namespace XuanYu.World.Tests.Maps;

public sealed class test_G05SourceResidencyIntegration
{
    [Fact]
    public void MultiWorkbench_UsesFileBackedSourceAndLightweightDocument()
    {
        using var a = new G02BHgtFixture("N24E120");
        using var b = new G02BHgtFixture("N24E121");
        b.SetHeight(1800, 1800, 2345);
        var wb = new Workbench();
        wb.ImportTerrainFiles([a.Path, b.Path]);
        Assert.Null(wb.TerrainSourceTile);
        Assert.Equal(129, wb.TerrainMap.HeightField.SamplesX);
        Assert.Equal(2, wb.TerrainDemEntries.Count);
        Assert.True(wb.TerrainSourceResidency!.Value.IsFileBacked);
        Assert.Equal(16, wb.TerrainSourceResidency!.Value.Capacity);
        var source = wb.G07PreviewSource!;
        Assert.NotNull(source);
        wb.SelectTerrainDem("N24E121");
        Assert.Equal((short)2345, wb.SelectedTerrainDemSummary!.Value.MaxElevation);
        Assert.Equal(new Vector4(121, 24, 122, 25), source.G07Selection!.Value);
        wb.SelectTerrain(true);
        Assert.Null(wb.SelectedTerrainDemSummary);
        Assert.Null(source.G07Selection);
        wb.ImportTerrain(a.Path);
        Assert.NotNull(wb.TerrainSourceTile);
        Assert.False(wb.TerrainSourceResidency!.Value.IsFileBacked);
        Assert.Equal(NasademTile.Side, wb.TerrainMap.HeightField.SamplesX);
    }

    [Fact]
    public void TwelveTileWorkbench_ReusesDecodedSourcesAcrossSelection()
    {
        string[] ids = ["N21E120", "N21E121", "N22E120", "N22E121",
            "N23E119", "N23E120", "N23E121", "N24E120", "N24E121",
            "N24E122", "N25E121", "N25E122"];
        var fixtures = new List<G02BHgtFixture>();
        try
        {
            foreach (string id in ids) fixtures.Add(new G02BHgtFixture(id));
            var wb = new Workbench();
            wb.ImportTerrainFiles(fixtures.Select(f => f.Path).ToArray());
            foreach (string id in ids)
            {
                wb.SelectTerrainDem(id);
                Assert.NotNull(wb.SelectedTerrainDemSummary);
            }
            wb.SelectTerrain(true);
            var warm = wb.TerrainSourceResidency!.Value;
            Assert.Equal(16, warm.Capacity);
            Assert.Equal(12, warm.ResidentCount);
            Assert.Equal(12L, warm.LoadCount);
            Assert.Equal(0L, warm.EvictedCount);
            foreach (string id in ids.Reverse()) wb.SelectTerrainDem(id);
            Assert.Equal(warm, wb.TerrainSourceResidency!.Value);
        }
        finally { foreach (var fixture in fixtures) fixture.Dispose(); }
    }
}