using XuanYu.Core.Geodesy;
using XuanYu.Editor.Preview.Terrain;
using XuanYu.Render;
using XuanYu.World.Maps;
using Xunit;

namespace XuanYu.World.Tests.Maps;

public sealed class TestG06WaterAtlas
{
    [Fact]
    public void Swb_PacksNorthSouthAndRejectsLabelsNearWater()
    {
        using var west = new G02BHgtFixture("n24e121");
        using var east = new G02BHgtFixture("n24e122");
        string swb = Path.ChangeExtension(west.Path, ".swb");
        try
        {
            var samples = new byte[NasademTile.SampleCount];
            samples[0] = 255;
            samples[^1] = 255;
            samples[(NasademTile.Side - 1) * NasademTile.Side + 15] = 255;
            File.WriteAllBytes(swb, samples);
            var catalog = new NasademTileCatalog([west.Path, east.Path]);
            var geo = new GeoTerrainRenderSession(catalog);
            Assert.Null(geo.G07WaterAtlas);
            geo.LoadWater(catalog, [new("N24E121", 24, 121)]);
            Assert.Equal(1, geo.LoadedWaterMaskCount);
            var atlas = Assert.IsType<RenderWaterAtlas>(geo.G07WaterAtlas);
            Assert.Equal(24, atlas.SouthLatitude);
            Assert.Equal(121, atlas.WestLongitude);
            Assert.Equal(1, atlas.LoadedCount);
            ReadOnlySpan<short> words = atlas.PackedSamples.Span;
            Assert.Equal((short)2, words[0]);
            Assert.Equal((short)1, words[1]);
            Assert.Equal((short)1, words[2]);
            Assert.Equal((short)0, words[3]);
            Assert.Equal(short.MinValue, words[4]);
            int north = 3600 * NasademTile.Side;
            Assert.NotEqual(0, words[4 + north / 16] & (1 << (north % 16)));
            int lastSouth = 3600;
            Assert.NotEqual(0, words[4 + lastSouth / 16] & (1 << (lastSouth % 16)));
            var coast = new GeoCoordinate(24d + 1d / 3600d, 121d + 15d / 3600d, 0d);
            Assert.True(GeoContourLabelWater.NearWater(atlas, coast));
            Assert.False(GeoContourLabelWater.NearWater(atlas, new(24.5d, 121.5d, 0d)));
            Assert.False(GeoContourLabelWater.NearWater(atlas, new(24.5d, 122.5d, 0d)));
            Assert.False(GeoContourLabelWater.NearWater(null, coast));
        }
        finally { File.Delete(swb); }
    }
}