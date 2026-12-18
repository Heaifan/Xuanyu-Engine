using Xunit;
using XuanYu.Editor.Preview.Terrain;
using XuanYu.World.Maps;

namespace XuanYu.World.Tests.Maps;

public sealed class test_G05OfflineCodec
{
    [Fact]
    public async Task OfflinePacks_RoundTripEverySampleAndLoadThroughG07()
    {
        using var west = new G02BHgtFixture("N24E120");
        using var east = new G02BHgtFixture("N24E121");
        west.SetHeight(1800, 1800, 1234);
        east.SetHeight(1800, 1800, 2345);
        east.SetHeight(0, 0, short.MinValue);
        east.SetHeight(3600, 3600, -32767);
        string dir = Path.Combine(AppContext.BaseDirectory, $"XYE-Offline-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            string x = Path.Combine(dir, "N24E120.xyt");
            string y = Path.Combine(dir, "N24E121.xyt");
            XYTerrainWriter.Write(west.Path, x);
            var result = XYTerrainWriter.Write(east.Path, y);
            Assert.True(result.PackBytes > 0);
            Assert.Equal(NasademTile.ByteLength, result.RawBytes);
            Assert.Equal(31, result.RawBlocks + result.DeflateBlocks +
                result.BrotliBlocks + result.DeltaBrotliBlocks);
            var original = east.Load();
            var restored = XYTerrainReader.ReadTile(y);
            Assert.Equal(original.TileId, restored.TileId);
            Assert.Equal(original.NoDataCount, restored.NoDataCount);
            Assert.Equal(original.MinElevation, restored.MinElevation);
            Assert.Equal(original.MaxElevation, restored.MaxElevation);
            Assert.True(original.SamplesNorthToSouth.Span.SequenceEqual(restored.SamplesNorthToSouth.Span),
                "离线地形包必须无损还原全部高程及 NoData。");
            foreach (int row in new[] { 0, 1, 119, 120, 239, 240, 3599, 3600 })
                foreach (int col in new[] { 0, 1, 1800, 3600 })
                    Assert.Equal(original.HeightAt(col, row), XYTerrainReader.ReadHeightAt(y, col, row));
            File.Delete(west.Path);
            File.Delete(east.Path);
            var catalog = NasademTileCatalog.Scan(dir);
            Assert.Equal(2, catalog.Count);
            var session = new GeoTerrainRenderSession(catalog, 4, useOverview: true,
                overviewCacheDirectory: Path.Combine(dir, "cache"), streamRaw: true);
            Assert.Equal(2, session.SourceCount);
            Assert.Equal(2, session.OverviewCount);
            using var cpu = await session.LoadG07DatasetAsync(null, 512);
            Assert.NotEmpty(cpu.Coverage.Leaves);
            Assert.Equal(1234d, cpu.SampleImportedHeight(24.5, 120.5));
            Assert.Equal(2345d, cpu.SampleImportedHeight(24.5, 121.5));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void CorruptedHeader_IsRejectedAtReaderEntry()
    {
        string output = Path.Combine(AppContext.BaseDirectory,
            $"XYE-G05D04-Bad-{Guid.NewGuid():N}.xyt");
        try
        {
            File.WriteAllBytes(output, new byte[28]);
            Assert.Throws<InvalidDataException>(() => XYTerrainReader.ReadInfo(output));
        }
        finally { File.Delete(output); }
    }
}